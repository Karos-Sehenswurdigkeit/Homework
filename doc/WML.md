flowchart TB
    subgraph View["Presentation Layer (WPF)"]
        MW["MainWindow (XAML Canvas + HUD)"]
        CAM["Camera / Render Transform"]
    end

    subgraph VM["Application Layer (ViewModel)"]
        GVM["GameViewModel (Loop, Input, Bindings)"]
    end

    subgraph Core["Domain & Simulation Layer (Pure C#)"]
        GW["GameWorld (Orbs, Boundary, Win/Lose)"]
        GSM["GameStateMachine (Menu/Play/Pause/End)"]
        PE["PhysicsEngine"]
        FAC["StageOrbFactory"]
        STR["Strategies (Gravity, Integrator, Absorption)"]
    end

    MW -->|"User Input (Click, Wheel)"| GVM
    GVM -->|"Render Snapshot / HUD State"| MW
    GVM -->|"ScreenToWorld / WorldToScreen"| CAM
    GVM -->|"Tick(dt), Fire(worldPos)"| GSM
    GSM --> GW
    GW --> PE
    GW --> FAC
    PE --> STR
