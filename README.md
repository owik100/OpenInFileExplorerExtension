# Open in File Explorer

A small Visual Studio extension that adds an **Open in File Explorer** command to the code editor, Solution Explorer and Git Changes context menus.
Right-click a file and Windows File Explorer opens the file's folder with the file selected.

## Features

- **Open in File Explorer** in the code editor's right-click menu.
- **Open in File Explorer** in Solution Explorer's right-click menu for files, right below **Copy Full Path**.
- **Open in File Explorer** in the Git Changes window's right-click menu for changed files and folders, right below **Open**.
- Opens the containing folder with the current file already selected.
- Hidden for documents without a file path, such as a new, unsaved file.
- Hidden in Solution Explorer when Visual Studio already shows its own **Open in File Explorer** for the file.
- Shows a message if the file was deleted or moved since it was opened.

## Requirements

- Visual Studio 2026, or Visual Studio 2022 version 17.14 or later

## Usage

**From the code editor**

1. Open any file in the code editor.
2. Right-click inside the editor.
3. Choose **Open in File Explorer**.

![Open in File Explorer in the code editor context menu](docs/images/code-editor.png)

**From Solution Explorer**

1. Right-click a file in Solution Explorer.
2. Choose **Open in File Explorer**, right below **Copy Full Path**.

![Open in File Explorer in the Solution Explorer context menu](docs/images/solution-explorer.png)

**From the Git Changes window**

1. Right-click a changed file, or a folder in tree view, in the Git Changes window.
2. Choose **Open in File Explorer**, right below **Open**.

![Open in File Explorer in the Git Changes context menu](docs/images/git-changes.png)

The command is not shown when more than one item is selected.

## License

This project is licensed under the [MIT License](LICENSE).
