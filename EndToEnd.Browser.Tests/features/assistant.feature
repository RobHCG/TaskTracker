@EndToEnd
Feature: Assistant
  As a user
  I want to ask the assistant to manage my tasks
  So that I don't have to do it by hand

  Scenario: Adding a task through the assistant
    When I ask the assistant to add a task
    Then the task appears in the task list
