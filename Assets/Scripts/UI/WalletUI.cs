using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RematchX.Blockchain
{
    /// <summary>
    /// UI Controller for Hedera wallet integration in RematchX
    /// Handles wallet connection, token display, and transaction interfaces
    /// </summary>
    public class WalletUI : MonoBehaviour
    {
        [Header("Wallet Connection UI")]
        [SerializeField] private GameObject walletConnectionPanel;
        [SerializeField] private Button connectWalletButton;
        [SerializeField] private Button disconnectWalletButton;
        [SerializeField] private TextMeshProUGUI connectionStatusText;
        [SerializeField] private TextMeshProUGUI accountIdText;

        [Header("Token Balance UI")]
        [SerializeField] private GameObject tokenBalancePanel;
        [SerializeField] private TextMeshProUGUI kickBalanceText;
        [SerializeField] private TextMeshProUGUI goalBalanceText;
        [SerializeField] private TextMeshProUGUI kickPendingText;
        [SerializeField] private TextMeshProUGUI goalPendingText;
        [SerializeField] private Button refreshBalanceButton;
        [SerializeField] private Button claimRewardsButton;

        [Header("Transaction UI")]
        [SerializeField] private GameObject transactionPanel;
        [SerializeField] private TMP_InputField transferAmountInput;
        [SerializeField] private TMP_InputField recipientAccountInput;
        [SerializeField] private TMP_Dropdown tokenTypeDropdown;
        [SerializeField] private Button transferButton;

        [Header("Exchange UI")]
        [SerializeField] private GameObject exchangePanel;
        [SerializeField] private TMP_InputField exchangeAmountInput;
        [SerializeField] private TMP_Dropdown exchangeDirectionDropdown;
        [SerializeField] private Button exchangeButton;
        [SerializeField] private TextMeshProUGUI exchangeRateText;

        [Header("Staking UI")]
        [SerializeField] private GameObject stakingPanel;
        [SerializeField] private TMP_InputField stakingAmountInput;
        [SerializeField] private Button startStakingButton;
        [SerializeField] private Button stopStakingButton;
        [SerializeField] private TextMeshProUGUI stakingStatusText;
        [SerializeField] private TextMeshProUGUI stakingRewardsText;

        [Header("Game Economy UI")]
        [SerializeField] private GameObject gameEconomyPanel;
        [SerializeField] private Button payEntryFeeButton;
        [SerializeField] private TextMeshProUGUI entryFeeText;
        [SerializeField] private TextMeshProUGUI lastRewardText;

        [Header("Notification UI")]
        [SerializeField] private GameObject notificationPanel;
        [SerializeField] private TextMeshProUGUI notificationText;
        [SerializeField] private Button closeNotificationButton;

        private bool isWalletConnected = false;

        private void Start()
        {
            InitializeUI();
            SubscribeToEvents();
            SetupButtonListeners();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void InitializeUI()
        {
            // Initialize UI state
            UpdateConnectionUI(false, "");
            UpdateTokenBalanceUI();
            UpdateExchangeRateUI();
            UpdateStakingUI();
            UpdateGameEconomyUI();
            
            // Hide notification panel initially
            if (notificationPanel != null)
                notificationPanel.SetActive(false);
        }

        private void SubscribeToEvents()
        {
            // Wallet events
            HederaWalletManager.OnWalletConnected += OnWalletConnected;
            HederaWalletManager.OnWalletDisconnected += OnWalletDisconnected;
            HederaWalletManager.OnTokenBalanceUpdated += OnTokenBalanceUpdated;
            HederaWalletManager.OnTransactionComplete += OnTransactionComplete;
            HederaWalletManager.OnError += OnError;

            // Token manager events
            RematchXTokenManager.OnTokensEarned += OnTokensEarned;
            RematchXTokenManager.OnTokensSpent += OnTokensSpent;
            RematchXTokenManager.OnStakingRewardEarned += OnStakingRewardEarned;
            RematchXTokenManager.OnPurchaseComplete += OnPurchaseComplete;
            RematchXTokenManager.OnInsufficientFunds += OnInsufficientFunds;
        }

        private void UnsubscribeFromEvents()
        {
            // Wallet events
            HederaWalletManager.OnWalletConnected -= OnWalletConnected;
            HederaWalletManager.OnWalletDisconnected -= OnWalletDisconnected;
            HederaWalletManager.OnTokenBalanceUpdated -= OnTokenBalanceUpdated;
            HederaWalletManager.OnTransactionComplete -= OnTransactionComplete;
            HederaWalletManager.OnError -= OnError;

            // Token manager events
            RematchXTokenManager.OnTokensEarned -= OnTokensEarned;
            RematchXTokenManager.OnTokensSpent -= OnTokensSpent;
            RematchXTokenManager.OnStakingRewardEarned -= OnStakingRewardEarned;
            RematchXTokenManager.OnPurchaseComplete -= OnPurchaseComplete;
            RematchXTokenManager.OnInsufficientFunds -= OnInsufficientFunds;
        }

        private void SetupButtonListeners()
        {
            // Wallet connection buttons
            if (connectWalletButton != null)
                connectWalletButton.onClick.AddListener(ConnectWallet);
            
            if (disconnectWalletButton != null)
                disconnectWalletButton.onClick.AddListener(DisconnectWallet);

            // Token balance buttons
            if (refreshBalanceButton != null)
                refreshBalanceButton.onClick.AddListener(RefreshBalances);
            
            if (claimRewardsButton != null)
                claimRewardsButton.onClick.AddListener(ClaimRewards);

            // Transaction buttons
            if (transferButton != null)
                transferButton.onClick.AddListener(TransferTokens);

            // Exchange buttons
            if (exchangeButton != null)
                exchangeButton.onClick.AddListener(ExchangeTokens);

            // Staking buttons
            if (startStakingButton != null)
                startStakingButton.onClick.AddListener(StartStaking);
            
            if (stopStakingButton != null)
                stopStakingButton.onClick.AddListener(StopStaking);

            // Game economy buttons
            if (payEntryFeeButton != null)
                payEntryFeeButton.onClick.AddListener(PayEntryFee);

            // Notification button
            if (closeNotificationButton != null)
                closeNotificationButton.onClick.AddListener(CloseNotification);
        }

        #region Button Handlers

        private void ConnectWallet()
        {
            if (HederaWalletManager.Instance != null)
            {
                HederaWalletManager.Instance.ConnectWallet();
                ShowNotification("Connecting to wallet...");
            }
        }

        private void DisconnectWallet()
        {
            if (HederaWalletManager.Instance != null)
            {
                HederaWalletManager.Instance.DisconnectWallet();
            }
        }

        private void RefreshBalances()
        {
            if (HederaWalletManager.Instance != null && isWalletConnected)
            {
                HederaWalletManager.Instance.RefreshBalances();
                ShowNotification("Refreshing balances...");
            }
        }

        private void ClaimRewards()
        {
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.Instance.ClaimPendingRewards();
                ShowNotification("Claiming pending rewards...");
            }
        }

        private void TransferTokens()
        {
            if (!isWalletConnected)
            {
                ShowNotification("Please connect your wallet first");
                return;
            }

            string amountStr = transferAmountInput?.text ?? "";
            string recipient = recipientAccountInput?.text ?? "";
            
            if (decimal.TryParse(amountStr, out decimal amount) && !string.IsNullOrEmpty(recipient))
            {
                string tokenId = tokenTypeDropdown?.value == 0 ? 
                    HederaWalletManager.Instance.kickTokenId : 
                    HederaWalletManager.Instance.goalTokenId;
                
                HederaWalletManager.Instance.TransferTokens(tokenId, recipient, amount);
                ShowNotification($"Transferring {amount} tokens to {recipient}...");
            }
            else
            {
                ShowNotification("Please enter valid amount and recipient");
            }
        }

        private void ExchangeTokens()
        {
            if (!isWalletConnected)
            {
                ShowNotification("Please connect your wallet first");
                return;
            }

            string amountStr = exchangeAmountInput?.text ?? "";
            
            if (decimal.TryParse(amountStr, out decimal amount))
            {
                bool kickToGoal = exchangeDirectionDropdown?.value == 0;
                
                if (RematchXTokenManager.Instance != null)
                {
                    bool success = kickToGoal ? 
                        RematchXTokenManager.Instance.ExchangeKickToGoal(amount) :
                        RematchXTokenManager.Instance.ExchangeGoalToKick(amount);
                    
                    if (success)
                    {
                        string direction = kickToGoal ? "KICK to GOAL" : "GOAL to KICK";
                        ShowNotification($"Exchanging {amount} {direction}...");
                    }
                }
            }
            else
            {
                ShowNotification("Please enter a valid amount");
            }
        }

        private void StartStaking()
        {
            if (!isWalletConnected)
            {
                ShowNotification("Please connect your wallet first");
                return;
            }

            string amountStr = stakingAmountInput?.text ?? "";
            
            if (decimal.TryParse(amountStr, out decimal amount))
            {
                if (RematchXTokenManager.Instance != null)
                {
                    bool success = RematchXTokenManager.Instance.StartStaking(amount);
                    
                    if (success)
                    {
                        ShowNotification($"Started staking {amount} GOAL tokens");
                        UpdateStakingUI();
                    }
                }
            }
            else
            {
                ShowNotification("Please enter a valid staking amount");
            }
        }

        private void StopStaking()
        {
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.Instance.StopStaking();
                ShowNotification("Stopped staking and claimed rewards");
                UpdateStakingUI();
            }
        }

        private void PayEntryFee()
        {
            if (RematchXTokenManager.Instance != null)
            {
                bool success = RematchXTokenManager.Instance.PayMatchEntryFee();
                
                if (success)
                {
                    ShowNotification("Match entry fee paid successfully!");
                }
            }
        }

        private void CloseNotification()
        {
            if (notificationPanel != null)
                notificationPanel.SetActive(false);
        }

        #endregion

        #region UI Updates

        private void UpdateConnectionUI(bool connected, string accountId)
        {
            isWalletConnected = connected;

            if (connectionStatusText != null)
                connectionStatusText.text = connected ? "Connected" : "Disconnected";

            if (accountIdText != null)
                accountIdText.text = connected ? $"Account: {accountId}" : "";

            if (connectWalletButton != null)
                connectWalletButton.gameObject.SetActive(!connected);

            if (disconnectWalletButton != null)
                disconnectWalletButton.gameObject.SetActive(connected);

            // Show/hide panels based on connection status
            if (tokenBalancePanel != null)
                tokenBalancePanel.SetActive(connected);

            if (transactionPanel != null)
                transactionPanel.SetActive(connected);

            if (exchangePanel != null)
                exchangePanel.SetActive(connected);

            if (stakingPanel != null)
                stakingPanel.SetActive(connected);

            if (gameEconomyPanel != null)
                gameEconomyPanel.SetActive(connected);
        }

        private void UpdateTokenBalanceUI()
        {
            if (HederaWalletManager.Instance != null)
            {
                decimal kickBalance = HederaWalletManager.Instance.GetKickBalance();
                decimal goalBalance = HederaWalletManager.Instance.GetGoalBalance();

                if (kickBalanceText != null)
                    kickBalanceText.text = $"KICK: {kickBalance:F2}";

                if (goalBalanceText != null)
                    goalBalanceText.text = $"GOAL: {goalBalance:F2}";
            }

            if (RematchXTokenManager.Instance != null)
            {
                decimal kickPending = RematchXTokenManager.Instance.GetPendingRewards("KICK");
                decimal goalPending = RematchXTokenManager.Instance.GetPendingRewards("GOAL");

                if (kickPendingText != null)
                    kickPendingText.text = $"Pending: {kickPending:F2}";

                if (goalPendingText != null)
                    goalPendingText.text = $"Pending: {goalPending:F2}";
            }
        }

        private void UpdateExchangeRateUI()
        {
            if (RematchXTokenManager.Instance != null && exchangeRateText != null)
            {
                decimal rate = RematchXTokenManager.Instance.KickToGoalRate;
                exchangeRateText.text = $"Rate: {rate} KICK = 1 GOAL";
            }
        }

        private void UpdateStakingUI()
        {
            if (RematchXTokenManager.Instance != null)
            {
                bool isStaking = RematchXTokenManager.Instance.IsStaking;

                if (stakingStatusText != null)
                    stakingStatusText.text = isStaking ? "Staking Active" : "Not Staking";

                if (startStakingButton != null)
                    startStakingButton.gameObject.SetActive(!isStaking);

                if (stopStakingButton != null)
                    stopStakingButton.gameObject.SetActive(isStaking);
            }
        }

        private void UpdateGameEconomyUI()
        {
            if (RematchXTokenManager.Instance != null && entryFeeText != null)
            {
                decimal entryFee = RematchXTokenManager.Instance.MatchEntryFee;
                entryFeeText.text = $"Entry Fee: {entryFee} KICK";
            }
        }

        private void ShowNotification(string message)
        {
            if (notificationPanel != null && notificationText != null)
            {
                notificationText.text = message;
                notificationPanel.SetActive(true);
                
                // Auto-hide after 3 seconds
                Invoke(nameof(CloseNotification), 3f);
            }
            
            Debug.Log($"Notification: {message}");
        }

        #endregion

        #region Event Handlers

        private void OnWalletConnected(string accountId)
        {
            UpdateConnectionUI(true, accountId);
            ShowNotification($"Wallet connected: {accountId}");
        }

        private void OnWalletDisconnected()
        {
            UpdateConnectionUI(false, "");
            ShowNotification("Wallet disconnected");
        }

        private void OnTokenBalanceUpdated(string tokenName, decimal balance)
        {
            UpdateTokenBalanceUI();
        }

        private void OnTransactionComplete(string transactionId)
        {
            ShowNotification($"Transaction completed: {transactionId}");
        }

        private void OnError(string error)
        {
            ShowNotification($"Error: {error}");
        }

        private void OnTokensEarned(string tokenType, decimal amount)
        {
            UpdateTokenBalanceUI();
            ShowNotification($"Earned {amount} {tokenType} tokens!");
            
            if (lastRewardText != null)
                lastRewardText.text = $"Last Reward: +{amount} {tokenType}";
        }

        private void OnTokensSpent(string tokenType, decimal amount)
        {
            UpdateTokenBalanceUI();
            ShowNotification($"Spent {amount} {tokenType} tokens");
        }

        private void OnStakingRewardEarned(decimal amount)
        {
            UpdateTokenBalanceUI();
            ShowNotification($"Staking reward: {amount} GOAL tokens!");
            
            if (stakingRewardsText != null)
                stakingRewardsText.text = $"Rewards Earned: {amount:F2} GOAL";
        }

        private void OnPurchaseComplete(string itemName)
        {
            ShowNotification($"Purchase completed: {itemName}");
        }

        private void OnInsufficientFunds(string message)
        {
            ShowNotification($"Insufficient funds: {message}");
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Shows a specific UI panel
        /// </summary>
        public void ShowPanel(string panelName)
        {
            switch (panelName.ToLower())
            {
                case "wallet":
                    if (walletConnectionPanel != null)
                        walletConnectionPanel.SetActive(true);
                    break;
                case "balance":
                    if (tokenBalancePanel != null)
                        tokenBalancePanel.SetActive(true);
                    break;
                case "transfer":
                    if (transactionPanel != null)
                        transactionPanel.SetActive(true);
                    break;
                case "exchange":
                    if (exchangePanel != null)
                        exchangePanel.SetActive(true);
                    break;
                case "staking":
                    if (stakingPanel != null)
                        stakingPanel.SetActive(true);
                    break;
                case "economy":
                    if (gameEconomyPanel != null)
                        gameEconomyPanel.SetActive(true);
                    break;
            }
        }

        /// <summary>
        /// Hides a specific UI panel
        /// </summary>
        public void HidePanel(string panelName)
        {
            switch (panelName.ToLower())
            {
                case "wallet":
                    if (walletConnectionPanel != null)
                        walletConnectionPanel.SetActive(false);
                    break;
                case "balance":
                    if (tokenBalancePanel != null)
                        tokenBalancePanel.SetActive(false);
                    break;
                case "transfer":
                    if (transactionPanel != null)
                        transactionPanel.SetActive(false);
                    break;
                case "exchange":
                    if (exchangePanel != null)
                        exchangePanel.SetActive(false);
                    break;
                case "staking":
                    if (stakingPanel != null)
                        stakingPanel.SetActive(false);
                    break;
                case "economy":
                    if (gameEconomyPanel != null)
                        gameEconomyPanel.SetActive(false);
                    break;
            }
        }

        #endregion
    }
}