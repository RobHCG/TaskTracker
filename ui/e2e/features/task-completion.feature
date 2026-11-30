@EndToEnd
Feature: Task completion notifications
  As a team member
  I want to be notified when a task is completed
  So that I know the work is done

  Scenario: Completing a task creates a notification
    Given I have an open task
    When I complete the task
    Then a notification for the task appears

  Scenario: Each task's checkbox is named after the task
    Given I have an open task
    Then the task's checkbox is labelled with its title
