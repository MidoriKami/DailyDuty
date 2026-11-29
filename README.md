# DailyDuty
[![Download count](https://img.shields.io/endpoint?url=https://qzysathwfhebdai6xgauhz4q7m0mzmrf.lambda-url.us-east-1.on.aws/DailyDuty)](https://github.com/MidoriKami/DailyDuty)

DailyDuty is a plugin for XIVLauncher and Dalamud that helps you keep track of recurring daily and weekly tasks in Final Fantasy XIV.

It's made for players who benefit from a reminder, making it easier to remember and complete tasks with daily or weekly rewards.

DailyDuty does **not** track Retainers or Free Companies. For those, use `Accountant` by `Ottermandias`.

## Configuration Window

Open the configuration window with `/dd` or `/dailyduty`.

Use this window to configure the available options for each DailyDuty module.

<img alt="DailyDuty configuration window showing daily modules" src="screenshots/configuration-daily.png" />

## Status Display

Check a module's status at a glance to see a summary of where things stand.

<img alt="Weekly module list and Challenge Log status" src="screenshots/module-status-weekly.png" />

## Data Display

The Data tab shows the current state of the information DailyDuty is tracking.

<img alt="Challenge Log data display" src="screenshots/challenge-log-data.png" />

## Module Configuration

Enable and configure each module independently using the gear button beside its name in the main window.

Every module has notification settings. Some also have module-specific options, such as choosing which entries count toward completion.

<img alt="Notification settings for a module" src="screenshots/notification-settings.png" />

For modules with configurable tracking, choose which entries count toward completion.

<img alt="Challenge Log tracking settings" src="screenshots/module-tracking-settings.png" />

## Timers Overlay

The Timers Overlay can show countdowns for selected modules. Customize its label, appearance, size, visibility, and behavior.

<img alt="Timers Overlay display settings" src="screenshots/timers-overlay-settings.png" />

## Todo Panel

Todo Panels show which tasks are still outstanding. Create multiple panels and choose which modules each one tracks—you can use different module combinations or repeat the same modules across panels.

Configure which modules each panel tracks, and choose when to hide the panel.

<img alt="Todo Panel visibility settings" src="screenshots/todo-panel-feature-settings.png" />

<img alt="Todo Panel module selection settings" src="screenshots/todo-panel-module-settings.png" />

Hover over an entry to see more detail about that module's status. Some entries are clickable and take you to the relevant place to complete the task.

Not every module provides a tooltip or a clickable action.

<img width="403" height="293" alt="Todo Panel entry with additional details" src="https://github.com/user-attachments/assets/1ecd7843-c16a-4b7a-a169-c4cf84a0d6b5" />

## Chat Notifications

DailyDuty can send chat messages when a task is available to complete.

You won't receive a notification for a task until there's something you can do. For example, Fashion Report notifications wait until the activity becomes available.

Completed tasks don't generate notifications. Use `/dd` to check the status of the modules.

Some notifications include clickable links that perform an action. Modules with these links explain what they do and let you enable or disable them.

**Chat messages are only visible to you; Dalamud plugins run client-side.**

Examples of chat notifications (not a complete list):

![img.png](img.png)
