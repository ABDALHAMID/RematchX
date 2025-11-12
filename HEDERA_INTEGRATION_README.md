# RematchX Hedera Blockchain Integration

This document explains how to integrate and use Hedera blockchain functionality in the RematchX Unity game, including KICK and GOAL token operations.

## Overview

The RematchX game now supports Hedera blockchain integration with the following features:
- **Wallet Connectivity**: Connect to HashPack and Blade wallets
- **Token Management**: Handle KICK and GOAL tokens
- **Game Economy**: Earn tokens through gameplay, purchase items, and stake tokens
- **Real-time Updates**: Live balance updates and transaction notifications

## Token Information

### KICK Token (0.0.7162611)
- **Type**: Utility Token
- **Purpose**: In-game currency for purchases and rewards
- **Earning Methods**: Kills, match wins, daily challenges
- **Uses**: Weapon skins, character customization, tournament entries

### GOAL Token (0.0.7162614)
- **Type**: Stablecoin
- **Purpose**: Premium currency for high-value transactions
- **Uses**: Battle passes, premium features, major purchases

## Setup Instructions

### 1. Prerequisites
- Unity 2021.3 LTS or later
- Hedera testnet account
- HashPack or Blade wallet extension

### 2. Project Setup
1. Ensure all scripts are in the `Assets/Scripts/` directory:
   - `HederaWalletManager.cs`
   - `RematchXTokenManager.cs`
   - `WalletUI.cs`
   - `GameBlockchainIntegration.cs`
   - `RematchXGameDemo.cs`

2. Create the blockchain demo scene:
   - Open `Assets/Scenes/BlockchainDemo.unity`
   - Add the blockchain manager scripts to a GameObject

### 3. Scene Configuration

#### Create the Blockchain Manager GameObject:
```
1. Create empty GameObject named "BlockchainManager"
2. Add the following components:
   - HederaWalletManager
   - RematchXTokenManager
   - GameBlockchainIntegration
```

#### Create UI Canvas:
```
1. Create UI Canvas
2. Add UI elements for:
   - Wallet connection button
   - Token balance displays
   - Game action buttons
   - Notification text
3. Add RematchXGameDemo script to manage UI
```

## Script Documentation

### HederaWalletManager
Manages wallet connections and Hedera network interactions.

**Key Methods:**
- `ConnectWallet()`: Initiates wallet connection
- `DisconnectWallet()`: Disconnects current wallet
- `GetAccountBalance()`: Retrieves account token balances
- `SendTransaction()`: Sends transactions to Hedera network

**Events:**
- `OnWalletConnected`: Fired when wallet connects successfully
- `OnWalletDisconnected`: Fired when wallet disconnects
- `OnConnectionError`: Fired when connection fails

### RematchXTokenManager
Handles KICK and GOAL token operations and game economy.

**Key Methods:**
- `AwardKill()`: Awards KICK tokens for player kills
- `AwardMatchWin()`: Awards KICK tokens for match victories
- `PurchaseWithKick()`: Purchase items using KICK tokens
- `PurchaseWithGoal()`: Purchase items using GOAL tokens
- `StakeTokens()`: Stake KICK tokens for rewards

**Configuration:**
```csharp
public decimal KickRewardPerKill = 10m;
public decimal KickRewardPerWin = 50m;
public decimal GoalExchangeRate = 0.1m; // 1 GOAL = 10 KICK
```

### GameBlockchainIntegration
Connects blockchain functionality to actual game events.

**Key Methods:**
- `StartMatch()`: Begins a new match (handles entry fees)
- `EndMatch(bool won)`: Ends match and awards rewards
- `RecordKill()`: Records player kill and awards tokens
- `PurchaseWeaponSkin()`: Purchase cosmetic items
- `RegisterForTournament()`: Tournament registration with fees

**Daily Challenges:**
- Kill targets: Configurable daily kill goals
- Win targets: Configurable daily win goals
- Automatic reward distribution

### WalletUI
Manages all UI interactions for wallet and token operations.

**UI Components:**
- Wallet connection status
- Token balance displays
- Transaction buttons
- Notification system
- Match statistics

## Game Integration Examples

### Basic Match Flow
```csharp
// Start a match
if (GameBlockchainIntegration.Instance.StartMatch())
{
    // Match started successfully
    // Player can now earn tokens through gameplay
}

// Record a kill during gameplay
GameBlockchainIntegration.Instance.RecordKill();
// Automatically awards KICK tokens

// End the match
GameBlockchainIntegration.Instance.EndMatch(playerWon);
// Awards victory bonus if won
```

### Purchase System
```csharp
// Purchase weapon skin with KICK tokens
bool success = GameBlockchainIntegration.Instance.PurchaseWeaponSkin("Dragon Slayer", 50m);

// Purchase battle pass with GOAL tokens
bool success = GameBlockchainIntegration.Instance.PurchaseBattlePass(10m);
```

### Staking System
```csharp
// Stake KICK tokens for passive rewards
bool success = RematchXTokenManager.Instance.StakeTokens(100m);
```

## Event System

The integration uses a comprehensive event system for real-time updates:

```csharp
// Subscribe to wallet events
HederaWalletManager.OnWalletConnected += OnWalletConnected;
HederaWalletManager.OnWalletDisconnected += OnWalletDisconnected;

// Subscribe to token events
RematchXTokenManager.OnBalanceUpdated += OnBalanceUpdated;
RematchXTokenManager.OnPurchaseComplete += OnPurchaseComplete;

// Subscribe to game events
GameBlockchainIntegration.OnKillCountChanged += OnKillCountChanged;
GameBlockchainIntegration.OnTokenRewardEarned += OnTokenRewardEarned;
```

## Testing and Demo

### Using the Demo Scene
1. Open `BlockchainDemo.unity` scene
2. Play the scene in Unity
3. Use the demo UI to test:
   - Wallet connection
   - Token balance display
   - Simulated gameplay events
   - Purchase transactions
   - Staking operations

### Demo Controls
- **Connect Wallet**: Simulates wallet connection
- **Start Match**: Begins a match with optional entry fee
- **Simulate Kill**: Awards kill rewards
- **End Match**: Ends match with random win/loss
- **Purchase Skin**: Tests item purchase system
- **Stake Tokens**: Tests token staking

## Configuration

### Token Rewards
Modify reward amounts in `RematchXTokenManager`:
```csharp
[Header("Reward Configuration")]
public decimal KickRewardPerKill = 10m;
public decimal KickRewardPerWin = 50m;
public decimal KickRewardPerDeath = -5m;
public decimal DailyChallengeReward = 100m;
```

### Daily Challenges
Configure daily targets in `GameBlockchainIntegration`:
```csharp
[Header("Daily Challenges")]
public int dailyKillsTarget = 10;
public int dailyWinsTarget = 3;
```

### Network Settings
Update network configuration in `HederaWalletManager`:
```csharp
[Header("Network Configuration")]
public bool useTestnet = true;
public string networkEndpoint = "https://testnet.mirrornode.hedera.com";
```

## Troubleshooting

### Common Issues

1. **Wallet Connection Fails**
   - Ensure wallet extension is installed and unlocked
   - Check network connectivity
   - Verify testnet configuration

2. **Token Transactions Fail**
   - Check account balance
   - Verify token associations
   - Ensure sufficient HBAR for transaction fees

3. **Balance Not Updating**
   - Check network connection
   - Verify token IDs are correct
   - Ensure wallet is properly connected

### Debug Logging
Enable debug logging in each manager script:
```csharp
[Header("Debug")]
public bool enableDebugLogging = true;
```

## Security Considerations

1. **Private Keys**: Never store private keys in the game
2. **Wallet Integration**: Use official wallet extensions only
3. **Transaction Validation**: Always validate transactions on-chain
4. **Rate Limiting**: Implement rate limiting for token operations
5. **Error Handling**: Proper error handling for all blockchain operations

## Future Enhancements

### Planned Features
- **NFT Integration**: Support for weapon/character NFTs
- **Marketplace**: In-game trading marketplace
- **Governance**: Token-based voting for game features
- **Cross-Game**: Token usage across multiple games
- **Mobile Wallets**: Support for mobile wallet apps

### Scalability
- **Batch Transactions**: Group multiple operations
- **Off-chain Tracking**: Local state management
- **Caching**: Balance and transaction caching
- **Optimization**: Gas fee optimization strategies

## Support and Resources

### Documentation
- [Hedera Documentation](https://docs.hedera.com/)
- [HashPack Wallet](https://www.hashpack.app/)
- [Blade Wallet](https://bladewallet.io/)

### Community
- [Hedera Discord](https://discord.gg/hedera)
- [RematchX Community](https://discord.gg/rematchx)

### Development
- Report issues on GitHub
- Contribute to the codebase
- Join development discussions

---

**Note**: This integration is designed for the Hedera testnet. For mainnet deployment, update network configurations and ensure proper security audits.