using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RematchX.Blockchain;

namespace RematchX.Demo
{
    /// <summary>
    /// Demo script showing how to integrate Hedera blockchain functionality
    /// into RematchX game events and UI
    /// </summary>
    public class RematchXGameDemo : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Button connectWalletButton;
        [SerializeField] private Button startMatchButton;
        [SerializeField] private Button endMatchButton;
        [SerializeField] private Button simulateKillButton;
        [SerializeField] private Button simulateDeathButton;
        [SerializeField] private Button purchaseSkinButton;
        [SerializeField] private Button stakingButton;

        [Header("Display Elements")]
        [SerializeField] private TextMeshProUGUI walletStatusText;
        [SerializeField] private TextMeshProUGUI kickBalanceText;
        [SerializeField] private TextMeshProUGUI goalBalanceText;
        [SerializeField] private TextMeshProUGUI matchStatsText;
        [SerializeField] private TextMeshProUGUI dailyChallengeText;
        [SerializeField] private TextMeshProUGUI notificationText;

        [Header("Demo Configuration")]
        [SerializeField] private float notificationDuration = 3f;
        [SerializeField] private decimal weaponSkinCost = 50m;
        [SerializeField] private decimal stakingAmount = 100m;

        private Coroutine notificationCoroutine;

        private void Start()
        {
            InitializeDemo();
            SetupEventListeners();
            UpdateUI();
        }

        private void OnDestroy()
        {
            RemoveEventListeners();
        }

        private void InitializeDemo()
        {
            // Initialize UI elements
            if (connectWalletButton != null)
                connectWalletButton.onClick.AddListener(OnConnectWalletClicked);
            
            if (startMatchButton != null)
                startMatchButton.onClick.AddListener(OnStartMatchClicked);
            
            if (endMatchButton != null)
                endMatchButton.onClick.AddListener(OnEndMatchClicked);
            
            if (simulateKillButton != null)
                simulateKillButton.onClick.AddListener(OnSimulateKillClicked);
            
            if (simulateDeathButton != null)
                simulateDeathButton.onClick.AddListener(OnSimulateDeathClicked);
            
            if (purchaseSkinButton != null)
                purchaseSkinButton.onClick.AddListener(OnPurchaseSkinClicked);
            
            if (stakingButton != null)
                stakingButton.onClick.AddListener(OnStakingClicked);

            // Set initial button states
            UpdateButtonStates();
        }

        private void SetupEventListeners()
        {
            // Subscribe to wallet events
            if (HederaWalletManager.Instance != null)
            {
                HederaWalletManager.OnWalletConnected += OnWalletConnected;
                HederaWalletManager.OnWalletDisconnected += OnWalletDisconnected;
                HederaWalletManager.OnConnectionError += OnConnectionError;
            }

            // Subscribe to token events
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.OnBalanceUpdated += OnBalanceUpdated;
                RematchXTokenManager.OnPurchaseComplete += OnPurchaseComplete;
                RematchXTokenManager.OnInsufficientFunds += OnInsufficientFunds;
                RematchXTokenManager.OnStakingComplete += OnStakingComplete;
            }

            // Subscribe to game events
            GameBlockchainIntegration.OnKillCountChanged += OnKillCountChanged;
            GameBlockchainIntegration.OnMatchStateChanged += OnMatchStateChanged;
            GameBlockchainIntegration.OnChallengeCompleted += OnChallengeCompleted;
            GameBlockchainIntegration.OnTokenRewardEarned += OnTokenRewardEarned;
        }

        private void RemoveEventListeners()
        {
            // Unsubscribe from wallet events
            if (HederaWalletManager.Instance != null)
            {
                HederaWalletManager.OnWalletConnected -= OnWalletConnected;
                HederaWalletManager.OnWalletDisconnected -= OnWalletDisconnected;
                HederaWalletManager.OnConnectionError -= OnConnectionError;
            }

            // Unsubscribe from token events
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.OnBalanceUpdated -= OnBalanceUpdated;
                RematchXTokenManager.OnPurchaseComplete -= OnPurchaseComplete;
                RematchXTokenManager.OnInsufficientFunds -= OnInsufficientFunds;
                RematchXTokenManager.OnStakingComplete -= OnStakingComplete;
            }

            // Unsubscribe from game events
            GameBlockchainIntegration.OnKillCountChanged -= OnKillCountChanged;
            GameBlockchainIntegration.OnMatchStateChanged -= OnMatchStateChanged;
            GameBlockchainIntegration.OnChallengeCompleted -= OnChallengeCompleted;
            GameBlockchainIntegration.OnTokenRewardEarned -= OnTokenRewardEarned;
        }

        #region Button Event Handlers

        private void OnConnectWalletClicked()
        {
            if (HederaWalletManager.Instance != null)
            {
                if (HederaWalletManager.Instance.IsConnected)
                {
                    HederaWalletManager.Instance.DisconnectWallet();
                }
                else
                {
                    HederaWalletManager.Instance.ConnectWallet();
                }
            }
        }

        private void OnStartMatchClicked()
        {
            if (GameBlockchainIntegration.Instance != null)
            {
                bool success = GameBlockchainIntegration.Instance.StartMatch();
                if (success)
                {
                    ShowNotification("Match started! Good luck!");
                }
                else
                {
                    ShowNotification("Cannot start match: Insufficient funds for entry fee");
                }
            }
        }

        private void OnEndMatchClicked()
        {
            if (GameBlockchainIntegration.Instance != null && GameBlockchainIntegration.Instance.IsInMatch)
            {
                // Simulate a random match result
                bool won = Random.Range(0f, 1f) > 0.5f;
                GameBlockchainIntegration.Instance.EndMatch(won);
                
                string result = won ? "Victory!" : "Defeat";
                ShowNotification($"Match ended: {result}");
            }
        }

        private void OnSimulateKillClicked()
        {
            if (GameBlockchainIntegration.Instance != null && GameBlockchainIntegration.Instance.IsInMatch)
            {
                GameBlockchainIntegration.Instance.RecordKill();
                ShowNotification("Enemy eliminated! +KICK tokens");
            }
            else
            {
                ShowNotification("Start a match first!");
            }
        }

        private void OnSimulateDeathClicked()
        {
            if (GameBlockchainIntegration.Instance != null && GameBlockchainIntegration.Instance.IsInMatch)
            {
                GameBlockchainIntegration.Instance.RecordDeath();
                ShowNotification("You were eliminated!");
            }
            else
            {
                ShowNotification("Start a match first!");
            }
        }

        private void OnPurchaseSkinClicked()
        {
            if (GameBlockchainIntegration.Instance != null)
            {
                string[] skinNames = { "Dragon Slayer", "Cyber Warrior", "Forest Guardian", "Neon Assassin" };
                string randomSkin = skinNames[Random.Range(0, skinNames.Length)];
                
                bool success = GameBlockchainIntegration.Instance.PurchaseWeaponSkin(randomSkin, weaponSkinCost);
                if (success)
                {
                    ShowNotification($"Purchased {randomSkin} skin!");
                }
            }
        }

        private void OnStakingClicked()
        {
            if (RematchXTokenManager.Instance != null)
            {
                bool success = RematchXTokenManager.Instance.StakeTokens(stakingAmount);
                if (success)
                {
                    ShowNotification($"Staked {stakingAmount} KICK tokens!");
                }
            }
        }

        #endregion

        #region Event Handlers

        private void OnWalletConnected(string accountId)
        {
            ShowNotification($"Wallet connected: {accountId}");
            UpdateUI();
        }

        private void OnWalletDisconnected()
        {
            ShowNotification("Wallet disconnected");
            UpdateUI();
        }

        private void OnConnectionError(string error)
        {
            ShowNotification($"Connection error: {error}");
        }

        private void OnBalanceUpdated(decimal kickBalance, decimal goalBalance)
        {
            UpdateBalanceDisplay();
        }

        private void OnPurchaseComplete(string itemName)
        {
            ShowNotification($"Purchase successful: {itemName}");
        }

        private void OnInsufficientFunds(string message)
        {
            ShowNotification($"Insufficient funds: {message}");
        }

        private void OnStakingComplete(decimal amount)
        {
            ShowNotification($"Staking complete: {amount} KICK");
        }

        private void OnKillCountChanged(int killCount)
        {
            UpdateMatchStats();
        }

        private void OnMatchStateChanged(bool inMatch)
        {
            UpdateButtonStates();
            UpdateMatchStats();
        }

        private void OnChallengeCompleted(string challengeName)
        {
            ShowNotification($"Daily challenge completed: {challengeName}!");
        }

        private void OnTokenRewardEarned(decimal amount)
        {
            ShowNotification($"Reward earned: {amount} tokens!");
        }

        #endregion

        #region UI Updates

        private void UpdateUI()
        {
            UpdateWalletStatus();
            UpdateBalanceDisplay();
            UpdateMatchStats();
            UpdateDailyChallenges();
            UpdateButtonStates();
        }

        private void UpdateWalletStatus()
        {
            if (walletStatusText != null && HederaWalletManager.Instance != null)
            {
                if (HederaWalletManager.Instance.IsConnected)
                {
                    walletStatusText.text = $"Connected: {HederaWalletManager.Instance.ConnectedAccountId}";
                    walletStatusText.color = Color.green;
                }
                else
                {
                    walletStatusText.text = "Wallet not connected";
                    walletStatusText.color = Color.red;
                }
            }
        }

        private void UpdateBalanceDisplay()
        {
            if (RematchXTokenManager.Instance != null)
            {
                if (kickBalanceText != null)
                {
                    kickBalanceText.text = $"KICK: {RematchXTokenManager.Instance.KickBalance:F2}";
                }

                if (goalBalanceText != null)
                {
                    goalBalanceText.text = $"GOAL: {RematchXTokenManager.Instance.GoalBalance:F2}";
                }
            }
        }

        private void UpdateMatchStats()
        {
            if (matchStatsText != null && GameBlockchainIntegration.Instance != null)
            {
                var integration = GameBlockchainIntegration.Instance;
                
                if (integration.IsInMatch)
                {
                    matchStatsText.text = $"IN MATCH\nKills: {integration.CurrentKills}\nDeaths: {integration.CurrentDeaths}\nK/D: {integration.KillDeathRatio:F2}";
                    matchStatsText.color = Color.yellow;
                }
                else
                {
                    matchStatsText.text = "Not in match";
                    matchStatsText.color = Color.gray;
                }
            }
        }

        private void UpdateDailyChallenges()
        {
            if (dailyChallengeText != null && GameBlockchainIntegration.Instance != null)
            {
                var integration = GameBlockchainIntegration.Instance;
                dailyChallengeText.text = $"Daily Progress:\nKills: {integration.CurrentDailyKills}/{integration.DailyKillsTarget}\nWins: {integration.CurrentDailyWins}/{integration.DailyWinsTarget}";
            }
        }

        private void UpdateButtonStates()
        {
            bool walletConnected = HederaWalletManager.Instance != null && HederaWalletManager.Instance.IsConnected;
            bool inMatch = GameBlockchainIntegration.Instance != null && GameBlockchainIntegration.Instance.IsInMatch;

            // Connect wallet button
            if (connectWalletButton != null)
            {
                var buttonText = connectWalletButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null)
                {
                    buttonText.text = walletConnected ? "Disconnect Wallet" : "Connect Wallet";
                }
            }

            // Match control buttons
            if (startMatchButton != null)
                startMatchButton.interactable = walletConnected && !inMatch;
            
            if (endMatchButton != null)
                endMatchButton.interactable = walletConnected && inMatch;

            // Game action buttons
            if (simulateKillButton != null)
                simulateKillButton.interactable = walletConnected && inMatch;
            
            if (simulateDeathButton != null)
                simulateDeathButton.interactable = walletConnected && inMatch;

            // Purchase buttons
            if (purchaseSkinButton != null)
                purchaseSkinButton.interactable = walletConnected;
            
            if (stakingButton != null)
                stakingButton.interactable = walletConnected;
        }

        private void ShowNotification(string message)
        {
            if (notificationText != null)
            {
                notificationText.text = message;
                notificationText.color = Color.white;

                // Stop previous notification coroutine
                if (notificationCoroutine != null)
                {
                    StopCoroutine(notificationCoroutine);
                }

                // Start new notification coroutine
                notificationCoroutine = StartCoroutine(HideNotificationAfterDelay());
            }

            Debug.Log($"Notification: {message}");
        }

        private IEnumerator HideNotificationAfterDelay()
        {
            yield return new WaitForSeconds(notificationDuration);
            
            if (notificationText != null)
            {
                notificationText.text = "";
            }
        }

        #endregion

        #region Public Methods for Testing

        /// <summary>
        /// Simulates earning tokens for testing purposes
        /// </summary>
        [ContextMenu("Test Token Reward")]
        public void TestTokenReward()
        {
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.Instance.AwardKill();
                ShowNotification("Test reward: 10 KICK tokens!");
            }
        }

        /// <summary>
        /// Simulates a complete match for testing
        /// </summary>
        [ContextMenu("Test Complete Match")]
        public void TestCompleteMatch()
        {
            StartCoroutine(SimulateCompleteMatch());
        }

        private IEnumerator SimulateCompleteMatch()
        {
            // Start match
            OnStartMatchClicked();
            yield return new WaitForSeconds(1f);

            // Simulate some kills
            for (int i = 0; i < 3; i++)
            {
                OnSimulateKillClicked();
                yield return new WaitForSeconds(0.5f);
            }

            // End match
            yield return new WaitForSeconds(2f);
            OnEndMatchClicked();
        }

        #endregion
    }
}