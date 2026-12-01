# TaskTracker

Two small services, built with ASP.NET Core 10, EF Core and RabbitMQ, an AI assistant, and a React and TypeScript UI:

- **Tasks**: a REST API for managing tasks. When a task is completed, it records a `TaskCompleted` event in an outbox, and a background worker publishes it.
- **Notifications**: consumes `TaskCompleted` and records one notification per completion, ignoring duplicate deliveries.
- **Assistant**: a chat API that manages tasks and reads notifications for you. It uses a fake model unless you configure Claude.
- **UI**: lists, adds, completes and deletes tasks, shows notifications as they arrive, and has a chat panel for the assistant.

Tasks and Notifications never call each other. They only meet through RabbitMQ. The assistant calls their APIs as a client, like the UI, and neither of them knows it exists. The UI calls all three.

## Tasks endpoints

| Method | Route | Success | Errors |
|---|---|---|---|
| `GET` | `/api/tasks` | 200 | |
| `GET` | `/api/tasks/{id}` | 200 | 404 |
| `POST` | `/api/tasks` | 201 + `Location` header | 400 |
| `PUT` | `/api/tasks/{id}` | 200 | 400, 404 |
| `DELETE` | `/api/tasks/{id}` | 204 | 404 |

Errors are returned as [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) (`application/problem+json`).

## Running it

### With Docker Compose (recommended)

**Prerequisite:** [Docker Desktop](https://www.docker.com/products/docker-desktop/), running.

```bash
docker compose up --build
```

This starts five containers:

| Service | Address | Notes |
|---|---|---|
| UI | `http://localhost:5100` | The built app, served by nginx, which also passes API calls to the services. |
| Tasks | `http://localhost:5080` | Applies database migrations on startup. Data is kept in the `tasks-data` volume. |
| Notifications | `http://localhost:5090` | Applies database migrations on startup, and waits for RabbitMQ to pass its healthcheck before starting. Data is kept in the `notifications-data` volume. |
| Assistant | `http://localhost:5110` | Keeps conversations in memory, so restarting it loses them. |
| RabbitMQ | dashboard at `http://localhost:15672` | Log in as `tasks` / `tasks` (local development only). Messages are kept in the `rabbitmq-data` volume. |

`docker compose down` stops and removes the containers. The volumes, and your data, are kept.

### A separate stack for AI evals

AI evals can delete or change any task, so they get their own copy of the system. It can run alongside the one above, and keeps its data inside its containers instead of in named volumes. Add `--build` after changing the code.

```bash
docker compose -f docker-compose.evals.yml up -d --wait --force-recreate
```

The same command resets it: new containers start with no tasks, notifications or messages. The UI is on port 6100, Tasks on 6080, Notifications on 6090 and the assistant on 6110. RabbitMQ isn't exposed.

To use Claude Haiku 5.5 instead of the fake model, put `ANTHROPIC_API_KEY=<your key>` in a file **outside this repository** and set `ANTHROPIC_ENV_FILE` to its path. Then run the same command with `-f docker-compose.real-model.yml` as well, which tells the assistant to use Claude. Each message is paid for and sent to Anthropic.

```bash
docker compose -f docker-compose.evals.yml -f docker-compose.real-model.yml up -d --wait --force-recreate
```

### Locally with the .NET SDK

**Prerequisites:** the [.NET 10 SDK](https://dotnet.microsoft.com/download) and the EF Core CLI tool:

```bash
dotnet tool install --global dotnet-ef --version 10.0.12
```

Build the solution:

```bash
dotnet build
```

Create the local SQLite database:

```bash
dotnet ef database update --project services/tasks/Tasks.Api
```

Start the API (it listens on `http://localhost:5019`):

```bash
dotnet run --project services/tasks/Tasks.Api --launch-profile http
```

Completed tasks' events are published to RabbitMQ on `localhost:5672`. The simplest way to run it is to start just the broker from the Compose file:

```bash
docker compose up rabbitmq
```

Without it, everything still works: events wait in the outbox (logging a warning every second) and are sent once the broker is reachable.

Notifications runs the same way (it listens on `http://localhost:5087`):

```bash
dotnet ef database update --project services/notifications/Notifications.Api
```

```bash
dotnet run --project services/notifications/Notifications.Api --launch-profile http
```

Unlike Tasks, Notifications connects to RabbitMQ as soon as it starts, so the broker must already be running. If it can't connect, the app stops.

### Working on the UI

**Prerequisite:** [Node.js](https://nodejs.org/) (CI uses version 26).

Start the services (the assistant brings the other two with it), then the Vite development server, which reloads as you save:

```bash
docker compose up --build -d assistant-api
cd ui
npm ci
npm run dev
```

It listens on `http://localhost:5173` and passes API calls to the Compose ports (5080, 5090 and 5110). The container on port 5100 keeps the old version until you rebuild it with `docker compose up --build -d`.

`npm run lint` checks the code, and `npm run build` type-checks it. The development server doesn't type-check.

### Configuration

| Setting | Default | Purpose |
|---|---|---|
| `ConnectionStrings:TasksDb` | `Data Source=tasks.db` | SQLite database file. Compose sets `/app/data/tasks.db`, inside the volume. |
| `ConnectionStrings:NotificationsDb` | `Data Source=notifications.db` | The Notifications database file. Compose sets `/app/data/notifications.db`. |
| `Database:MigrateOnStartup` | `false` | Both services: apply EF Core migrations when the app starts. Compose turns this on; in production, migrations would run as a separate deployment step. |
| `RabbitMq:HostName` | `localhost` | Both services. Compose sets `rabbitmq`, the broker's service name. |
| `RabbitMq:Port` | `5672` | |
| `RabbitMq:UserName` / `RabbitMq:Password` | `tasks` / `tasks` | Local development only. |
| `Services:Tasks` | `http://localhost:5080` | The assistant: where the Tasks API is. Compose sets `http://tasks-api:8080`. |
| `Services:Notifications` | `http://localhost:5090` | The assistant: where the Notifications API is. Compose sets `http://notifications-api:8080`. |
| `Model` | `fake` | The assistant: `fake`, or a Claude model name. Claude also needs `ANTHROPIC_API_KEY`. |

As environment variables, replace `:` with `__`, for example `Database__MigrateOnStartup=true`.

## Using the app

With Compose running, open `http://localhost:5100`.

- Type a task and press **Add**. The UI only sets the title; use the API to set a description.
- Tick a task to complete it, and untick it to reopen it.
- Its notification appears within a few seconds: the panel checks for new ones every three seconds.
- Ask the assistant to do it for you. The fake model only understands `list`, `add <title>`, `complete <id>`, `delete <id>` and `notifications`.

## Using the API

All examples use the Docker Compose port, `http://localhost:5080`. If you're running the Tasks service with `dotnet run` instead, use port 5019. Responses below are real output, formatted for readability. More example requests are in [`Tasks.Api.http`](services/tasks/Tasks.Api/Tasks.Api.http), which is set up for `dotnet run` (port 5019).

The `curl` examples are written for **bash** (macOS, Linux, or Git Bash on Windows). In **PowerShell**, the one-line examples work as they are (in Windows PowerShell 5.1, type `curl.exe` instead of `curl`). The examples that send JSON have a PowerShell version underneath them.

### Create a task

```bash
curl -i -X POST http://localhost:5080/api/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":"Write the README","description":"Cover setup, endpoints and design decisions"}'
```

In PowerShell:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/tasks -ContentType 'application/json' -Body '{"title":"Write the README","description":"Cover setup, endpoints and design decisions"}' | ConvertTo-Json
```

`201 Created`, with a `Location` header pointing at the new task:

```http
Location: http://localhost:5080/api/tasks/1
```
```json
{
  "id": 1,
  "title": "Write the README",
  "description": "Cover setup, endpoints and design decisions",
  "isComplete": false,
  "createdAt": "2026-10-09T14:01:35.3169515Z"
}
```

`title` is required (max 200 characters). `description` is optional (max 2000).

### List all tasks

```bash
curl http://localhost:5080/api/tasks
```

`200 OK`:

```json
[
  {
    "id": 1,
    "title": "Write the README",
    "description": "Cover setup, endpoints and design decisions",
    "isComplete": false,
    "createdAt": "2026-10-09T14:01:35.3169515Z"
  }
]
```

### Get one task

```bash
curl http://localhost:5080/api/tasks/1
```

`200 OK` with the task, or `404 Not Found` if it doesn't exist.

### Update a task

`PUT` replaces the task's editable fields, so send all of them:

```bash
curl -X PUT http://localhost:5080/api/tasks/1 \
  -H "Content-Type: application/json" \
  -d '{"title":"Write the README","description":"Cover setup, endpoints and design decisions","isComplete":true}'
```

In PowerShell:

```powershell
Invoke-RestMethod -Method Put -Uri http://localhost:5080/api/tasks/1 -ContentType 'application/json' -Body '{"title":"Write the README","description":"Cover setup, endpoints and design decisions","isComplete":true}' | ConvertTo-Json
```

`200 OK`:

```json
{
  "id": 1,
  "title": "Write the README",
  "description": "Cover setup, endpoints and design decisions",
  "isComplete": true,
  "createdAt": "2026-10-09T14:01:35.3169515Z"
}
```

When this changes a task from not complete to complete, the API records a `TaskCompleted` event, which is published within about a second (see [Events](#events)).

### Delete a task

```bash
curl -i -X DELETE http://localhost:5080/api/tasks/1
```

`204 No Content`, with an empty body.

### Errors

A task that doesn't exist returns `404 Not Found`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "traceId": "00-673fcd438d05f4bc2051ff84b6a94062-f560224d8105ab71-00"
}
```

Invalid input returns `400 Bad Request`, listing each problem by field:

```bash
curl -X POST http://localhost:5080/api/tasks \
  -H "Content-Type: application/json" \
  -d '{"title":""}'
```

In PowerShell 7 (`-SkipHttpErrorCheck` shows the error body instead of throwing an exception):

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/tasks -ContentType 'application/json' -Body '{"title":""}' -SkipHttpErrorCheck | ConvertTo-Json
```
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Title": ["The Title field is required."]
  },
  "traceId": "00-6fc297b67e561abfa810ecb6e1e3d6f6-431afc4718f21aac-00"
}
```

## Events

An **event** records something that has happened. There's one so far, `TaskCompleted`. On its way through RabbitMQ, an event travels as a **message**: the event as a JSON body, plus RabbitMQ properties such as `message_id`.

When a task changes from not complete to complete, the Tasks service publishes `TaskCompleted` to the durable topic exchange `tasks` with routing key `task.completed`. It does not publish when an already-complete task is updated or when a task is reopened. Completing a reopened task again publishes a new event with a new `eventId`.

A real message, as shown in the RabbitMQ dashboard:

```json
{
  "eventId": "8bd95168-5139-4a6e-8574-6c3d064d9d64",
  "taskId": 3,
  "title": "Caught by the queue",
  "completedAt": "2026-10-13T13:02:37.5199989Z"
}
```

Message properties: `message_id` is the `eventId`, `content_type` is `application/json`, and `delivery_mode` is `2` (persistent).

The Tasks service creates the exchange but no queues. Each consumer creates and binds its own queue, so a message published while no queue is bound is dropped.

### The outbox

The Tasks service never publishes during a request. When a task is completed, it saves the task and the `TaskCompleted` event to the outbox (the `OutboxMessages` table) in the **same** database save, so either both are saved or neither is. A background worker in the Tasks service checks the outbox every second, publishes each unsent event (oldest first), and records when it was sent (`SentAt`).

If RabbitMQ is down, the request still succeeds and the event waits in the outbox. The worker logs a warning on each attempt and sends the event once the broker is back. Checked by stopping RabbitMQ in Compose: a task completed during the outage was notified about two minutes later, when the broker returned, with its original `completedAt`.

An event can occasionally be published twice (for example, if the app stops between publishing it and saving `SentAt`). It carries the same `eventId` both times, so Notifications ignores the duplicate.

Notifications creates:

| Queue | Bound to | Purpose |
|---|---|---|
| `notifications.task-completed` | `tasks`, with `task.completed` | Durable. Messages wait here while Notifications is down. |
| `notifications.task-completed.dead-letter` | (dead-letter target) | Messages that Notifications can't process are moved here instead of being retried forever, so they can be inspected and replayed. |

## Notifications

`GET /api/notifications` lists recorded notifications, newest first. On port 5090 with Compose:

```bash
curl http://localhost:5090/api/notifications
```

`200 OK`, for a task that was completed in the Tasks service about 230 ms earlier:

```json
[
  {
    "eventId": "84b95e9c-666d-442f-8a86-1426b15bfa13",
    "taskId": 5,
    "taskTitle": "Notify me",
    "completedAt": "2026-10-15T15:08:08.2190454Z",
    "notifiedAt": "2026-10-15T15:08:08.4490414Z"
  }
]
```

How each message is handled:

| Outcome | What happens |
|---|---|
| A new `eventId` | A notification is saved, then the message is acknowledged |
| An `eventId` already recorded (a duplicate delivery) | Nothing is saved, and the message is acknowledged |
| The message can't be processed (bad JSON, a database error) | It's rejected without requeue, so RabbitMQ moves it to the dead-letter queue |
| The app is shutting down mid-message | Nothing; RabbitMQ redelivers the unacknowledged message later |

## Running the tests

```bash
dotnet test
```

No database, broker or running API is needed for most tests (43 of 49): they create their own in-memory databases and use a fake event publisher, or leave the consumer out. The assistant's use a stub in place of the two APIs. Two categories need more:

| Category | Tests | Needs |
|---|---|---|
| `Integration` | 4 | Docker running. They start their own throwaway RabbitMQ container. |
| `EndToEnd` | 2 | The whole system running with `docker compose up`. |

To run only the tests that need nothing:

```bash
dotnet test --filter "TestCategory!=Integration&TestCategory!=EndToEnd"
```

### The contract test

The `TaskCompleted` event is covered by a consumer-driven contract test ([PactNet](https://github.com/pact-foundation/pact-net)):

1. **Notifications** (the consumer) describes the message it needs, and proves it can handle it. This writes the contract to [`pacts/Notifications-Tasks.json`](pacts/Notifications-Tasks.json).
2. **Tasks** (the provider) builds its real event with its real JSON settings, and checks it against that file.

The contract only lists what Notifications uses, so the Tasks service can add fields freely, but renaming or removing one that Notifications relies on (or changing how names are written, such as switching to snake_case) fails its build.

The contract file is kept in the repo. If Notifications' expectations change, run its tests first so the file is regenerated, then the Tasks service's.

### The API end-to-end tests

`EndToEnd.Tests` checks the whole flow through the running containers, as two [Reqnroll](https://reqnroll.net/) scenarios: completing a task creates a notification, and completing a reopened task creates another. It only talks HTTP and references neither service's code, like any other client.

With the containers running (see [With Docker Compose](#with-docker-compose-recommended)):

```bash
dotnet test EndToEnd.Tests
```

- **They poll instead of sleeping.** The notification arrives within about a second of the task being completed, so the tests check every 250 ms and stop as soon as it's there, giving up after 10 seconds. A fixed sleep would be slower when things are fast and flaky when they're slow.
- **Each scenario uses a unique title** (containing a GUID), because the Compose volumes keep data from earlier runs.
- **The addresses are configurable.** `TASKS_API_URL` and `NOTIFICATIONS_API_URL` default to `http://localhost:5080` and `http://localhost:5090`.

### The browser end-to-end tests

`EndToEnd.Browser.Tests` drives the UI in Chromium with [Playwright](https://playwright.dev/), as three scenarios: completing a task creates a notification, each checkbox is named after its task, and asking the assistant to add a task puts it in the list. The scenarios are written in Gherkin and run by [playwright-bdd](https://github.com/vitalets/playwright-bdd).

The first time, install the packages and the browser:

```bash
cd EndToEnd.Browser.Tests
npm ci
npx playwright install chromium
```

Then, with the containers running:

```bash
npm test
```

- **They test the built UI**, so rebuild with `docker compose up --build -d` after changing it.
- **The address is configurable.** `UI_URL` defaults to `http://localhost:5100`. Set it to `http://localhost:5173` to test the development server.
- **To watch them run,** use `npx bddgen` and then `npx playwright test --ui`.

### How they fail

Checked by breaking the system on purpose:

| What's wrong | API tests | Browser tests |
|---|---|---|
| Notifications is stopped | The connection to port 5090 is refused. The event waits in the queue and is recorded when Notifications starts again. | The notification scenario fails after 10 seconds: expected 1, received 0. |
| Notifications is running, but its queue isn't bound to the exchange | Fail after 10 seconds with `Expected 1 notification(s) for 'End-to-end …' within 10s` (2 in the reopened scenario). This event is never recorded, even after the binding is restored, because nothing was there to hold it. | The notification scenario fails after 10 seconds: expected 1, received 0. |
| The UI is stopped | Not affected. | The connection to port 5100 is refused. |

## Continuous integration

GitHub Actions runs four jobs on every pull request and every push to `main`:

| Job | What it does | Waits for |
|---|---|---|
| `build-and-test` | Builds the solution, then runs the unit and API tests, the contract tests (consumer first) and the integration tests | |
| `ui-build` | Lints, type-checks and builds the UI | |
| `end-to-end-api` | Runs the API end-to-end tests against the two services and RabbitMQ | `build-and-test` |
| `end-to-end-browser` | Lints and type-checks the browser tests, then runs them against the whole Compose stack | `build-and-test`, `ui-build` |

## Project structure

```
services/
  tasks/
    Tasks.Api/
      Controllers/   HTTP only: routing and status codes
      Services/      Business logic (ITaskService, TaskService)
      Data/          EF Core DbContext and the UTC converter
      Models/        Entities (TaskItem, OutboxMessage)
      Contracts/     Request DTOs and validation rules
      Events/        TaskCompleted, IEventPublisher and the RabbitMQ publisher
      Outbox/        OutboxDispatcher (one round of sending) and the background service that runs it every second
      Migrations/    EF Core migrations
      Dockerfile
    Tasks.Tests/
      TaskServiceTests.cs              Unit tests against in-memory SQLite
      OutboxDispatcherTests.cs         Sending, marking sent, and retrying after a failed publish
      TasksApiTests.cs                 API integration tests via WebApplicationFactory
      RabbitMqEventPublisherTests.cs   Publisher test against a real RabbitMQ (Testcontainers)
      TaskCompletedContractTests.cs    Provider side of the contract test (Pact)
      FakeEventPublisher.cs            Records published events, or fails on demand
  notifications/
    Notifications.Api/
      Controllers/   GET /api/notifications
      Services/      NotificationRecorder (writes, exactly once) and NotificationReader (reads)
      Messaging/     TaskCompletedConsumer (the RabbitMQ background service) and its settings
      Messages/      Notifications' own copy of the TaskCompleted shape
      Contracts/     The response DTO
      Data/          EF Core DbContext, entity, and the UTC converter
      Migrations/    EF Core migrations
      Dockerfile
    Notifications.Tests/
      NotificationRecorderTests.cs     The idempotency rule, against in-memory SQLite
      TaskCompletedConsumerTests.cs    The real consumer against a real RabbitMQ (Testcontainers)
      NotificationsApiTests.cs         API integration tests, with the consumer removed
      TaskCompletedContractTests.cs    Consumer side of the contract test; writes the pact file
  assistant/
    Assistant.Api/
      Chat/          POST /api/assistant/chat, the instructions and the conversations
      Tools/         What the model can do: calls to the Tasks and Notifications APIs
      Models/        FakeModel, which follows fixed rules
      Dockerfile
    Assistant.Tests/
      TaskTrackerToolsTests.cs         The tools, against a stub of the two APIs
      ChatApiTests.cs                  API integration tests, with the stub and fake models
      StubApi.cs                       Gives set answers and records requests
ui/
  src/
    main.tsx                         Starts React
    App.tsx                          The page
    TaskList.tsx                     Lists, adds, completes and deletes tasks
    NotificationList.tsx             Polls for notifications
    AssistantPanel.tsx               Chats with the assistant
    api.ts                           HTTP calls and readable error messages
    types.ts                         The shapes of the APIs' JSON
  vite.config.ts                     Development server and its API proxy
  nginx.conf                         Serves the built app and proxies the APIs
  Dockerfile
EndToEnd.Tests/
  Features/                          Gherkin scenarios, run through the APIs
  TaskCompletionSteps.cs             Step definitions
  TasksApi.cs, NotificationsApi.cs   Refit API clients
  TestDependencies.cs                Dependency injection
EndToEnd.Browser.Tests/
  features/                          Gherkin scenarios, run through the browser
  steps/                             Step definitions
  pages/                             Page objects
  fixtures.ts                        Dependency injection, through Playwright fixtures
pacts/
  Notifications-Tasks.json         The contract between the two services
.github/workflows/ci.yml
docker-compose.yml
docker-compose.evals.yml
docker-compose.real-model.yml
TaskTracker.slnx
```

## Design decisions

- **Thin controllers, logic in a service.** Controllers only deal with HTTP and map results to status codes. The service holds the logic, which keeps it testable without a web server.
- **Request DTOs instead of binding to the entity.** Callers can only send the fields they're allowed to set, so they can't supply their own `Id` or `CreatedAt`.
- **Validation at the boundary.** Rules live on the request DTOs as DataAnnotations, and `[ApiController]` rejects invalid input with a 400 before any of my code runs.
- **Consistent errors that don't leak.** Unexpected exceptions become a ProblemDetails 500 without internal details. This is covered by a test.
- **`TimeProvider` instead of `DateTime.UtcNow`.** The clock is injected, so tests can freeze time and assert exact values.
- **Timestamps are always UTC.** SQLite stores dates without a time zone, so in both services a value converter, applied by convention to every `DateTime`, re-marks values as UTC when they're read back. New date columns can't forget, and tests cover it.
- **SQLite.** Zero setup for anyone cloning the repo. The connection string lives in configuration, so tests swap in their own database without any code changes.
- **Events go through an interface.** `TaskService` depends on `IEventPublisher`, not on RabbitMQ, so tests use a fake and the broker could be swapped by changing one class.
- **A transactional outbox.** The event is saved in the same transaction as the task and published later by a background worker, so a completed task's event can't be lost if RabbitMQ is down, and the API never announces a change that didn't save.
- **Producers own exchanges, consumers own queues.** The Tasks service doesn't know who is listening, so adding a consumer needs no change here.
- **Least-privilege containers.** The services run as a non-root user and can only write to their data folders, not to their own code. The UI's nginx also runs as a non-root user, and can't write to the app or its own configuration.
- **A proxy instead of CORS.** The browser only talks to the UI's own address, and nginx (or Vite in development) passes API calls on, so the services need no CORS settings. The cost is that the routes are listed in both `nginx.conf` and `vite.config.ts`.
- **Validation in the UI is for convenience.** It catches a blank title early and words it for users, but the API still checks every request. The 200-character limit is repeated in the UI.
- **No contract test between the UI and the services.** They live in one repo and are released together, so the browser tests are the safety net. Pact earns its keep between the services, which can change independently.
- **An idempotent consumer, in two layers.** Notifications first checks whether the `eventId` is already recorded. A unique index on `EventId` is the real guarantee: if two copies of a message arrive at the same moment, the second insert fails, and the consumer treats that specific failure as "already handled".
- **Acknowledge only after saving.** A crash between the two means RabbitMQ redelivers the message, which is exactly why duplicates must be handled.
- **A dead-letter queue instead of endless retries.** A message that can't be processed would otherwise loop forever.
- **One DI scope per message.** The consumer is a long-lived background service, so it creates a fresh scope (and DbContext) for each message, as ASP.NET does for each HTTP request.
- **No shared event class between the services.** Each defines the shape it uses, so they can change independently. A consumer-driven contract test keeps them in step, using each service's real JSON settings.
- **Writes and reads kept apart.** `NotificationRecorder` owns the idempotency rules, and `NotificationReader` owns ordering and the response shape.
- **Notifications waits for RabbitMQ to be healthy.** Compose's healthcheck means "ready", not just "started".

## Testing approach

There are three levels in each service, because each one catches bugs the others can't:

- **Unit tests** call the service classes directly and check the logic in detail. They're fast and point straight at the failing method. They use a real SQLite database in memory rather than EF's InMemory provider, which doesn't behave like a real database. They clear EF's change tracker before reading data back, so they prove data was saved rather than just held in memory.
- **Outbox tests** run the dispatcher against in-memory SQLite with a fake publisher that can be switched to failing. They prove a message is sent and marked sent, isn't sent twice, and survives a failed publish to go out on the next round.
- **API integration tests** run the whole app in memory with `WebApplicationFactory`, with RabbitMQ faked, and check what a caller sees: routing, validation, status codes, DI wiring and error handling. None of that runs in the unit tests.
- **A broker integration test** publishes through the real RabbitMQ publisher to a throwaway RabbitMQ container (Testcontainers) and reads the message back, checking the exchange, routing key, payload and properties. It's the only test that doesn't use the fake publisher.

Notifications follows the same pattern:

- **Unit tests** pin the idempotency rule: a new event is saved, the same event twice gives one notification, a new event for the same task gives a second one, and the database itself rejects a duplicate `EventId`.
- **Broker integration tests** start the real app against a throwaway RabbitMQ and publish hand-written JSON, as the Tasks service would. To prove a duplicate was ignored without waiting a fixed time, the test publishes a different "marker" event last: with one consumer processing in order, once the marker is recorded, both copies of the duplicate have been handled.
- **API integration tests** start the app with the consumer removed, so they never touch a broker.

Between the two services, a **contract test** checks the one thing neither service's own tests can see: that the message the Tasks service sends is the message Notifications needs. Its other tests stay green if it renames a field, because it's still consistent with itself; only the contract test notices.

Over the whole system, a few **end-to-end tests** run the real flow through the containers. There are deliberately few: the levels below already cover the details, so these prove the pieces are wired together (the Compose file, ports, the exchange and the queue binding), which no other test can.

- **Through the APIs**, they cover the flow between the services, including completing a reopened task.
- **Through the browser**, they cover what only the UI can show: that the page, the proxy and the polling work together, that each checkbox has an accessible name, and that the assistant's changes reach the task list.

## What I'd do next

- Return response DTOs instead of the `TaskItem` entity, so the API contract can't change by accident when the database model does
- Pagination on `GET /api/tasks`
- Authentication
- Delete sent events from the outbox after a while, so the table doesn't grow forever
- Lock events in the outbox while sending them, before running several Tasks service instances, so two workers don't send the same event (Notifications would ignore the duplicate, but it's wasted work)
- Quieten EF's query logging: the outbox check logs a query every second
- Retries with back-off for temporary failures, before a message is dead-lettered
- A separate RabbitMQ user per service, and named connections so the dashboard shows which service is which
- A Pact Broker, if the services move to separate repos or teams
- Refresh the UI's task list when you return to the tab, so it can't go stale
- A browser test for overlapping actions, with slow API responses
- Generate the UI's types from the services' OpenAPI descriptions, so they can't drift
