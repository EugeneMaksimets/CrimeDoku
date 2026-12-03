# Crimedoku

A mobile logic puzzle about murder mysteries, made with Unity.

The map of a house is a square grid divided into rooms. The player places all characters on the grid: one per row and one per column, following their clues. When everyone is placed, the murderer is the only person who is alone in a room with the victim.

> Work in progress. Right now the project has the core game logic and tests, but no playable scenes yet.

## Requirements

- **Unity 6000.6.7f1** (install it with Unity Hub)
- **Git LFS**: images, sounds and other big files are stored with it

## Getting started

```bash
git lfs install
git clone https://github.com/EugeneMaksimets/CrimeDoku.git
```

Then open Unity Hub, click **Add**, choose the `CrimeDoku` folder and open the project.

`git lfs install` is needed only once per computer.

## Running the tests

1. In Unity open **Window → General → Test Runner**.
2. Choose the **EditMode** tab.
3. Click **Run All**. All tests must be green.

## Project structure

```
Assets/Crimedoku/
├── Scripts/Domain/        Game logic in pure C#. No Unity code here.
│   ├── Grid/              The grid, cells and positions
│   ├── Room/              Rooms
│   └── Level/             A level and the level validator
└── Tests/EditMode/        Tests for the Domain code
    └── Domain/TestUtils/  Helpers that make test levels quickly
```

The Domain code lives in its own assembly, `Crimedoku.Domain`, with **No Engine References** turned on. Because of this, the compiler does not let anyone use `UnityEngine` in the game logic. The logic stays easy to test and does not depend on scenes or UI.

## How we work

- **Tests first (TDD).** Write a failing test, then write the code that makes it pass.
- **Code style** is described in `.editorconfig`. Use *Format Document* in your IDE before you commit.
- **Comments** explain *why* the code is written this way, not *what* one line does. Use simple English.
- **Commit messages** follow [Conventional Commits](https://www.conventionalcommits.org/):

| Prefix      | When to use it                                   |
|-------------|--------------------------------------------------|
| `feat:`     | A new feature or game rule                       |
| `fix:`      | A bug fix                                        |
| `refactor:` | The code changes, but the behaviour stays the same |
| `test:`     | Only tests change                                |
| `docs:`     | Documentation or comments                        |
| `style:`    | Formatting only                                  |
| `chore:`    | Project setup, packages, git settings            |
