# RematchX — Hedera Wallet UI Integration

This Unity project integrates a complete Hedera Wallet UI for RematchX, including:
- A dedicated scene: `Assets/Scenes/WalletUIDemo.unity`
- A `WalletUI` controller that wires buttons and panels
- A `HederaWalletManager` for connecting HashPack/Blade and refreshing balances
- A `RematchXTokenManager` for KICK/GOAL rewards, exchange, and staking logic
- Optional `GameBlockchainIntegration` hooks for match and challenge events

## Prerequisites
- Unity Hub + Unity Editor (2021.3 LTS or newer recommended)
- Windows 10/11 (tested on Windows)
- For blockchain features: Hedera testnet account via HashPack or Blade
- Optional: Node.js if you also use the token scripts (external to this repo)

## Quick Start
1. Open the project in Unity (`RematchX-master/`).
2. Load the scene `Assets/Scenes/WalletUIDemo.unity`.
3. Press Play. Use the Wallet panel to connect, view balances, and test actions.

## Key Scenes & Scripts
- `Assets/Scenes/WalletUIDemo.unity`
  - Demo scene containing all panels: Wallet connection, Balances, Transactions, Exchange, Staking, Game Economy, Notifications.

- `Assets/Scripts/WalletUI.cs`
  - Central UI controller. Initializes panels, subscribes to events, and updates labels.

- `Assets/Scripts/HederaWalletManager.cs`
  - Manages wallet connection for HashPack/Blade. Emits events for connection and balance updates.

- `Assets/Scripts/RematchXTokenManager.cs`
  - Defines KICK/GOAL economics (reward rates, exchange rates, staking). Stub methods for awarding, purchases, and exchanges.

- `Assets/Scripts/GameBlockchainIntegration.cs` (optional)
  - Hooks game events (matches, kills/deaths, daily challenges) to token rewards. Can be disabled if not needed.

## Using the Wallet UI
- Connect: Choose HashPack or Blade from the Wallet panel.
- Balances: View KICK/GOAL and refresh via the manager.
- Actions: Try send/receive, exchange, stake/unstake in the demo UI.
- Game Economy: Preview typical reward flows and purchases.
- Notifications: See in-UI feedback for each action.

## Building
- Editor Play Mode: Press Play in the `WalletUIDemo` scene.
- WebGL: Use Unity’s Build Settings to target WebGL. If running from a terminal, ensure only one Unity instance is open to avoid batchmode aborts.

## Known Notes
- PowerShell console `System.ArgumentOutOfRangeException` warnings are benign; they relate to console buffer size, not Unity.
- Ensure only one Unity instance is open when building from command line.
- If your wallet or network changes, adapt `HederaWalletManager` configuration accordingly.

## Repo Layout (Unity)
```
RematchX-master/
├── Assets/
│   ├── Scenes/WalletUIDemo.unity
│   ├── Scripts/WalletUI.cs
│   ├── Scripts/HederaWalletManager.cs
│   ├── Scripts/RematchXTokenManager.cs
│   └── Scripts/GameBlockchainIntegration.cs
├── Packages/
├── ProjectSettings/
└── (Unity caches: Library/, Temp/, etc.)
```

## Contributing
Pull requests are welcome. For significant changes, please open an issue to discuss what you’d like to change. If you use external token scripts, keep them in a separate folder or repository and reference their outputs (token IDs, memos, logos) in the Unity UI as needed.