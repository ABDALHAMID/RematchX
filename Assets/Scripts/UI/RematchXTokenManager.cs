using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RematchX.Blockchain
{
    /// <summary>
    /// Manages KICK and GOAL token operations for RematchX game economy
    /// Handles rewards, purchases, staking, and token exchanges
    /// </summary>
    public class RematchXTokenManager : MonoBehaviour
    {
        [Header("Token Configuration")]
        public string kickTokenId = "0.0.7162611"; // KICK utility token
        public string goalTokenId = "0.0.7162614"; // GOAL stablecoin

        [Header("Reward Configuration")]
        public decimal kickRewardPerKill = 10m;
        public decimal kickRewardPerWin = 50m;
        public decimal kickRewardPerDeath = -5m; // Penalty for deaths
        public decimal dailyChallengeReward = 100m;
        public decimal tournamentParticipationReward = 25m;

        [Header("Economy Configuration")]
        public decimal goalExchangeRate = 0.1m; // 1 GOAL = 10 KICK
        public decimal stakingRewardRate = 0.05m; // 5% annual return
        public decimal matchEntryFee = 20m; // KICK tokens
        public decimal minimumStakeAmount = 100m;
        public decimal matchEntryFeeKick = 20m; // KICK tokens for match entry
        public decimal kickToGoalRate = 10m; // 10 KICK = 1 GOAL
        public decimal goalToUsdRate = 1m; // 1 GOAL = 1 USD
        public decimal goalStakingReward = 0.1m; // GOAL staking reward rate

        // Token operation events
        public static event Action<decimal, decimal> OnBalanceUpdated;
        public static event Action<string> OnPurchaseComplete;
        public static event Action<string> OnInsufficientFunds;
        public static event Action<string, decimal> OnTokensEarned; // Fixed signature: token type and amount
        public static event Action<string, decimal> OnTokensSpent; // Added missing event
        public static event Action<decimal> OnStakingComplete;
        public static event Action<decimal> OnStakingRewardEarned; // Added missing event

        // Game state
        private Dictionary<string, decimal> pendingRewards = new Dictionary<string, decimal>();
        private Dictionary<string, DateTime> stakingStartTimes = new Dictionary<string, DateTime>();
        private bool isStaking = false;
        
        // Singleton instance
        public static RematchXTokenManager Instance { get; private set; }

        // Token balance properties
        public decimal KickBalance { get; private set; } = 0m;
        public decimal GoalBalance { get; private set; } = 0m;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeTokenManager();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Subscribe to wallet events
            HederaWalletManager.OnWalletConnected += OnWalletConnected;
            HederaWalletManager.OnWalletDisconnected += OnWalletDisconnected;
            HederaWalletManager.OnTokenBalanceUpdated += OnTokenBalanceUpdated;
        }

        private void OnDestroy()
        {
            // Unsubscribe from events
            HederaWalletManager.OnWalletConnected -= OnWalletConnected;
            HederaWalletManager.OnWalletDisconnected -= OnWalletDisconnected;
            HederaWalletManager.OnTokenBalanceUpdated -= OnTokenBalanceUpdated;
        }

        private void InitializeTokenManager()
        {
            Debug.Log("RematchX Token Manager initialized");
            
            // Initialize pending rewards
            pendingRewards["KICK"] = 0;
            pendingRewards["GOAL"] = 0;
        }

        #region Game Rewards System

        /// <summary>
        /// Awards KICK tokens for winning a match
        /// </summary>
        public void AwardMatchWin()
        {
            AwardKickTokens(kickRewardPerWin, "Match Victory");
        }

        /// <summary>
        /// Awards KICK tokens for eliminating an opponent
        /// </summary>
        public void AwardKill()
        {
            AwardKickTokens(kickRewardPerKill, "Elimination");
        }

        /// <summary>
        /// Awards KICK tokens for completing daily challenges
        /// </summary>
        public void AwardDailyChallenge(decimal amount)
        {
            AwardKickTokens(amount, "Daily Challenge");
        }

        /// <summary>
        /// Awards KICK tokens for tournament participation
        /// </summary>
        public void AwardTournamentParticipation(decimal amount)
        {
            AwardKickTokens(amount, "Tournament Participation");
        }

        private void AwardKickTokens(decimal amount, string reason)
        {
            pendingRewards["KICK"] += amount;
            Debug.Log($"Earned {amount} KICK tokens for {reason}. Pending: {pendingRewards["KICK"]}");
            OnTokensEarned?.Invoke("KICK", amount);
        }

        #endregion

        #region Purchase System

        /// <summary>
        /// Attempts to purchase an in-game item with KICK tokens
        /// </summary>
        public bool PurchaseWithKick(string itemName, decimal cost)
        {
            if (!HederaWalletManager.Instance.IsWalletConnected)
            {
                OnInsufficientFunds?.Invoke("Wallet not connected");
                return false;
            }

            decimal kickBalance = HederaWalletManager.Instance.GetKickBalance();
            
            if (kickBalance >= cost)
            {
                // In a real implementation, this would trigger a blockchain transaction
                Debug.Log($"Purchasing {itemName} for {cost} KICK tokens");
                OnTokensSpent?.Invoke("KICK", cost);
                OnPurchaseComplete?.Invoke(itemName);
                return true;
            }
            else
            {
                OnInsufficientFunds?.Invoke($"Insufficient KICK tokens. Need {cost}, have {kickBalance}");
                return false;
            }
        }

        /// <summary>
        /// Attempts to purchase an in-game item with GOAL tokens
        /// </summary>
        public bool PurchaseWithGoal(string itemName, decimal cost)
        {
            if (!HederaWalletManager.Instance.IsWalletConnected)
            {
                OnInsufficientFunds?.Invoke("Wallet not connected");
                return false;
            }

            decimal goalBalance = HederaWalletManager.Instance.GetGoalBalance();
            
            if (goalBalance >= cost)
            {
                Debug.Log($"Purchasing {itemName} for {cost} GOAL tokens");
                OnTokensSpent?.Invoke("GOAL", cost);
                OnPurchaseComplete?.Invoke(itemName);
                return true;
            }
            else
            {
                OnInsufficientFunds?.Invoke($"Insufficient GOAL tokens. Need {cost}, have {goalBalance}");
                return false;
            }
        }

        /// <summary>
        /// Pays match entry fee with KICK tokens
        /// </summary>
        public bool PayMatchEntryFee()
        {
            return PurchaseWithKick("Match Entry", matchEntryFeeKick);
        }

        #endregion

        #region Token Exchange

        /// <summary>
        /// Exchanges KICK tokens for GOAL tokens
        /// </summary>
        public bool ExchangeKickToGoal(decimal kickAmount)
        {
            if (!HederaWalletManager.Instance.IsWalletConnected)
            {
                OnInsufficientFunds?.Invoke("Wallet not connected");
                return false;
            }

            decimal kickBalance = HederaWalletManager.Instance.GetKickBalance();
            
            if (kickBalance >= kickAmount)
            {
                decimal goalAmount = kickAmount / kickToGoalRate;
                Debug.Log($"Exchanging {kickAmount} KICK for {goalAmount} GOAL");
                
                // In a real implementation, this would involve blockchain transactions
                OnTokensSpent?.Invoke("KICK", kickAmount);
                OnTokensEarned?.Invoke("GOAL", goalAmount);
                
                return true;
            }
            else
            {
                OnInsufficientFunds?.Invoke($"Insufficient KICK tokens for exchange");
                return false;
            }
        }

        /// <summary>
        /// Exchanges GOAL tokens for KICK tokens
        /// </summary>
        public bool ExchangeGoalToKick(decimal goalAmount)
        {
            if (!HederaWalletManager.Instance.IsWalletConnected)
            {
                OnInsufficientFunds?.Invoke("Wallet not connected");
                return false;
            }

            decimal goalBalance = HederaWalletManager.Instance.GetGoalBalance();
            
            if (goalBalance >= goalAmount)
            {
                decimal kickAmount = goalAmount * kickToGoalRate;
                Debug.Log($"Exchanging {goalAmount} GOAL for {kickAmount} KICK");
                
                OnTokensSpent?.Invoke("GOAL", goalAmount);
                OnTokensEarned?.Invoke("KICK", kickAmount);
                
                return true;
            }
            else
            {
                OnInsufficientFunds?.Invoke($"Insufficient GOAL tokens for exchange");
                return false;
            }
        }

        #endregion

        #region Staking System

        /// <summary>
        /// Starts staking GOAL tokens for rewards
        /// </summary>
        public bool StartStaking(decimal amount)
        {
            if (!HederaWalletManager.Instance.IsWalletConnected)
            {
                OnInsufficientFunds?.Invoke("Wallet not connected");
                return false;
            }

            decimal goalBalance = HederaWalletManager.Instance.GetGoalBalance();
            
            if (goalBalance >= amount && !isStaking)
            {
                isStaking = true;
                stakingStartTimes["GOAL"] = DateTime.UtcNow;
                
                Debug.Log($"Started staking {amount} GOAL tokens");
                OnTokensSpent?.Invoke("GOAL", amount);
                
                // Start staking reward coroutine
                StartCoroutine(StakingRewardCoroutine());
                
                return true;
            }
            else
            {
                string message = isStaking ? "Already staking" : "Insufficient GOAL tokens";
                OnInsufficientFunds?.Invoke(message);
                return false;
            }
        }

        /// <summary>
        /// Stakes tokens (alias for StartStaking for compatibility)
        /// </summary>
        public bool StakeTokens(decimal amount)
        {
            return StartStaking(amount);
        }

        /// <summary>
        /// Stops staking and claims rewards
        /// </summary>
        public void StopStaking()
        {
            if (isStaking)
            {
                isStaking = false;
                CalculateAndAwardStakingRewards();
                Debug.Log("Staking stopped and rewards claimed");
            }
        }

        private IEnumerator StakingRewardCoroutine()
        {
            while (isStaking)
            {
                yield return new WaitForSeconds(86400f); // 24 hours
                
                if (isStaking)
                {
                    CalculateAndAwardStakingRewards();
                }
            }
        }

        private void CalculateAndAwardStakingRewards()
        {
            if (stakingStartTimes.ContainsKey("GOAL"))
            {
                TimeSpan stakingDuration = DateTime.UtcNow - stakingStartTimes["GOAL"];
                decimal daysStaked = (decimal)stakingDuration.TotalDays;
                decimal rewardAmount = goalStakingReward * daysStaked;
                
                pendingRewards["GOAL"] += rewardAmount;
                OnStakingRewardEarned?.Invoke(rewardAmount);
                
                Debug.Log($"Staking reward earned: {rewardAmount} GOAL for {daysStaked:F2} days");
            }
        }

        #endregion

        #region Pending Rewards Management

        /// <summary>
        /// Claims all pending rewards and transfers them to wallet
        /// </summary>
        public void ClaimPendingRewards()
        {
            if (!HederaWalletManager.Instance.IsWalletConnected)
            {
                Debug.LogWarning("Cannot claim rewards: Wallet not connected");
                return;
            }

            foreach (var reward in pendingRewards)
            {
                if (reward.Value > 0)
                {
                    Debug.Log($"Claiming {reward.Value} {reward.Key} tokens");
                    
                    // In a real implementation, this would trigger blockchain transactions
                    // For now, we'll just clear the pending rewards
                    pendingRewards[reward.Key] = 0;
                }
            }
            
            // Refresh wallet balances
            HederaWalletManager.Instance.RefreshBalances();
        }

        /// <summary>
        /// Gets pending reward amount for a specific token
        /// </summary>
        public decimal GetPendingRewards(string tokenType)
        {
            return pendingRewards.ContainsKey(tokenType) ? pendingRewards[tokenType] : 0;
        }

        #endregion

        #region Event Handlers

        private void OnWalletConnected(string accountId)
        {
            Debug.Log($"Token Manager: Wallet connected - {accountId}");
        }

        private void OnWalletDisconnected()
        {
            Debug.Log("Token Manager: Wallet disconnected");
            
            // Stop staking if active
            if (isStaking)
            {
                StopStaking();
            }
        }

        private void OnTokenBalanceUpdated(string tokenName, decimal balance)
        {
            Debug.Log($"Token Manager: {tokenName} balance updated - {balance}");
            
            // Update local balance properties
            if (tokenName == "KICK" || tokenName == kickTokenId)
            {
                KickBalance = balance;
            }
            else if (tokenName == "GOAL" || tokenName == goalTokenId)
            {
                GoalBalance = balance;
            }
        }

        #endregion

        #region Public Getters

        public decimal KickRewardPerWin => kickRewardPerWin;
        public decimal KickRewardPerKill => kickRewardPerKill;
        public decimal MatchEntryFee => matchEntryFeeKick;
        public decimal KickToGoalRate => kickToGoalRate;
        public decimal GoalToUsdRate => goalToUsdRate;
        public bool IsStaking => isStaking;

        #endregion
    }
}