1. Presentation / User Interface

MonoGame · Interface
- Main menu and player profile screen.
- Game screen and level rendering.
- XML script editor.
- Run and Reset buttons.
- Error messages and game results.


2. Script Engine

XML · XSD · DOM · XPath
- Receives the XML script.
- Validates its structure.
- Parses the XML into commands.
- Interprets commands in their correct order.
- Controls the execution progress.


3. Game Logic

Gameplay · Rules · Physics
- Manages the player and game objects.
- Handles movement and jumping.
- Detects collisions.
- Manages traps, creatures and generators.
- Handles levels, score and progression.


4. Data Management

XML · XSD · Serialization · Files
- Loads level configurations.
- Creates and manages player profiles.
- Saves and restores games.
- Maintains game history.
- Validates stored XML documents.


5. Reporting

XSLT · HTML · XML
- Generates player reports.
- Generates the global game-history index.
- Generates HTML high-score pages.

```mermaid
flowchart TD
    U["Player / User"]

    UI["Presentation / User Interface<br/>MonoGame"]
    SE["Script Engine<br/>XML Validation and Parsing"]
    GL["Game Logic<br/>Player, Levels, Collisions"]
    DM["Data Management<br/>Loading and Saving XML"]
    RP["Reporting<br/>XSLT Transformations"]
    OUT["HTML Reports<br/>and XML Index"]

    U --> UI
    UI -->|"XML script + Run"| SE
    SE -->|"Interpreted commands"| GL
    GL -->|"Game state and results"| UI

    UI -->|"Load / Save requests"| DM
    DM -->|"Level configuration and saved data"| GL

    DM -->|"Player and game history XML"| RP
    RP --> OUT
```