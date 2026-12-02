# Open in File Explorer

A small Visual Studio extension that adds an **Open in File Explorer** command to the code editor and Solution Explorer context menus.
Right-click an open file or a file in Solution Explorer and Windows File Explorer opens the file's folder with the file selected.

## Features

- **Open in File Explorer** in the code editor's right-click menu.
- **Open in File Explorer** in Solution Explorer's right-click menu for files, right below **Copy Full Path**.
- Opens the containing folder with the current file already selected.
- Hidden for documents without a file path, such as a new, unsaved file.
- Shows a message if the file was deleted or moved since it was opened.

## Requirements

- Visual Studio 2026, or Visual Studio 2022 version 17.14 or later

## Usage

**From the code editor**

1. Open any file in the code editor.
2. Right-click inside the editor.
3. Choose **Open in File Explorer**.

**From Solution Explorer**

1. Right-click a file in Solution Explorer.
2. Choose **Open in File Explorer**, right below **Copy Full Path**.

The command is not shown when more than one item is selected.

## License

This project is licensed under the [MIT License](LICENSE).
