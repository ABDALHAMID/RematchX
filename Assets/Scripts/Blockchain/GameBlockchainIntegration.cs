using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RematchX.Blockchain
{
    /// <summary>
    /// Integrates blockchain functionality with RematchX game events
    /// Handles automatic token rewards, match entry fees, and game economy
    /// </summary>
    public class GameBlockchainIntegration : MonoBehaviour
    {
        [Header("Game Events Configuration")]
        [SerializeField] private bool enableAutomaticRewards = true;
        [SerializeField] private bool requireEntryFee = false;
        [SerializeField] private float rewardDelay = 1f; // Delay before awarding tokens

        [Header("Match Statistics")]
        [SerializeField] private int currentKills = 0;
        [SerializeField] private int currentDeaths = 0;
        [SerializeField] private bool isInMatch = false;
        [SerializeField] private DateTime matchStartTime;

        [Header("Daily Challenges")]
        [SerializeField] private int dailyKillsTarget = 10;
        [SerializeField] private int dailyWinsTarget = 3;
        [SerializeField] private int currentDailyKills = 0;
        [SerializeField] private int currentDailyWins = 0;
        [SerializeField] private DateTime lastResetDate;

        public static event Action<int> OnKillCountChanged;
        public static event Action<bool> OnMatchStateChanged;
        public static event Action<string> OnChallengeCompleted;
        public static event Action<decimal> OnTokenRewardEarned;

        // Singleton instance
        public static GameBlockchainIntegration Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeGameIntegration();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Subscribe to token manager events
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.OnPurchaseComplete += OnPurchaseComplete;
                RematchXTokenManager.OnInsufficientFunds += OnInsufficientFunds;
            }

            // Check daily reset
            CheckDailyReset();
        }

        private void OnDestroy()
        {
            // Unsubscribe from events
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.OnPurchaseComplete -= OnPurchaseComplete;
                RematchXTokenManager.OnInsufficientFunds -= OnInsufficientFunds;
            }
        }

        private void InitializeGameIntegration()
        {
            Debug.Log("Game Blockchain Integration initialized");
            
            // Initialize daily challenge tracking
            lastResetDate = DateTime.Today;
            LoadDailyProgress();
        }

        #region Match Management

        /// <summary>
        /// Starts a new match (call this when match begins)
        /// </summary>
        public bool StartMatch()
        {
            if (requireEntryFee && RematchXTokenManager.Instance != null)
            {
                // Check if player can pay entry fee
                if (!RematchXTokenManager.Instance.PayMatchEntryFee())
                {
                    Debug.LogWarning("Cannot start match: Insufficient funds for entry fee");
                    return false;
                }
            }

            isInMatch = true;
            matchStartTime = DateTime.UtcNow;
            currentKills = 0;
            currentDeaths = 0;

            Debug.Log("Match started");
            OnMatchStateChanged?.Invoke(true);

            return true;
        }

        /// <summary>
        /// Ends the current match
        /// </summary>
        /// <param name="won">Whether the player won the match</param>
        public void EndMatch(bool won)
        {
            if (!isInMatch) return;

            isInMatch = false;
            TimeSpan matchDuration = DateTime.UtcNow - matchStartTime;

            Debug.Log($"Match ended. Won: {won}, Duration: {matchDuration.TotalMinutes:F1} minutes, Kills: {currentKills}");

            if (enableAutomaticRewards && RematchXTokenManager.Instance != null)
            {
                StartCoroutine(AwardMatchRewards(won, matchDuration));
            }

            // Update daily progress
            if (won)
            {
                currentDailyWins++;
                CheckDailyChallenges();
            }

            OnMatchStateChanged?.Invoke(false);
            SaveDailyProgress();
        }

        private IEnumerator AwardMatchRewards(bool won, TimeSpan matchDuration)
        {
            yield return new WaitForSeconds(rewardDelay);

            if (won)
            {
                // Award match win bonus
                RematchXTokenManager.Instance.AwardMatchWin();
                OnTokenRewardEarned?.Invoke(RematchXTokenManager.Instance.KickRewardPerWin);
                
                Debug.Log($"Match victory reward awarded: {RematchXTokenManager.Instance.KickRewardPerWin} KICK");
            }

            // Award bonus for long matches (survival bonus)
            if (matchDuration.TotalMinutes > 10)
            {
                decimal survivalBonus = (decimal)(matchDuration.TotalMinutes / 10) * 5; // 5 KICK per 10 minutes
                RematchXTokenManager.Instance.AwardDailyChallenge(survivalBonus);
                OnTokenRewardEarned?.Invoke(survivalBonus);
                
                Debug.Log($"Survival bonus awarded: {survivalBonus} KICK for {matchDuration.TotalMinutes:F1} minute match");
            }
        }

        #endregion

        #region Kill/Death Tracking

        /// <summary>
        /// Records a player kill (call this when player eliminates an opponent)
        /// </summary>
        public void RecordKill()
        {
            currentKills++;
            currentDailyKills++;

            Debug.Log($"Kill recorded. Match kills: {currentKills}, Daily kills: {currentDailyKills}");

            if (enableAutomaticRewards && RematchXTokenManager.Instance != null)
            {
                StartCoroutine(AwardKillReward());
            }

            OnKillCountChanged?.Invoke(currentKills);
            CheckDailyChallenges();
            SaveDailyProgress();
        }

        /// <summary>
        /// Records a player death (call this when player is eliminated)
        /// </summary>
        public void RecordDeath()
        {
            currentDeaths++;
            Debug.Log($"Death recorded. Match deaths: {currentDeaths}");
        }

        private IEnumerator AwardKillReward()
        {
            yield return new WaitForSeconds(rewardDelay);

            RematchXTokenManager.Instance.AwardKill();
            OnTokenRewardEarned?.Invoke(RematchXTokenManager.Instance.KickRewardPerKill);
            
            Debug.Log($"Kill reward awarded: {RematchXTokenManager.Instance.KickRewardPerKill} KICK");
        }

        #endregion

        #region Daily Challenges

        private void CheckDailyReset()
        {
            if (DateTime.Today > lastResetDate)
            {
                // Reset daily progress
                currentDailyKills = 0;
                currentDailyWins = 0;
                lastResetDate = DateTime.Today;
                
                Debug.Log("Daily challenges reset");
                SaveDailyProgress();
            }
        }

        private void CheckDailyChallenges()
        {
            // Check daily kills challenge
            if (currentDailyKills >= dailyKillsTarget && currentDailyKills - 1 < dailyKillsTarget)
            {
                CompleteDailyChallenge("Daily Kills", 50m); // 50 KICK reward
            }

            // Check daily wins challenge
            if (currentDailyWins >= dailyWinsTarget && currentDailyWins - 1 < dailyWinsTarget)
            {
                CompleteDailyChallenge("Daily Wins", 100m); // 100 KICK reward
            }
        }

        private void CompleteDailyChallenge(string challengeName, decimal reward)
        {
            Debug.Log($"Daily challenge completed: {challengeName}");
            
            if (RematchXTokenManager.Instance != null)
            {
                RematchXTokenManager.Instance.AwardDailyChallenge(reward);
                OnTokenRewardEarned?.Invoke(reward);
            }

            OnChallengeCompleted?.Invoke(challengeName);
        }

        #endregion

        #region In-Game Purchases

        /// <summary>
        /// Attempts to purchase a weapon skin with KICK tokens
        /// </summary>
        public bool PurchaseWeaponSkin(string skinName, decimal cost)
        {
            if (RematchXTokenManager.Instance != null)
            {
                return RematchXTokenManager.Instance.PurchaseWithKick($"Weapon Skin: {skinName}", cost);
            }
            return false;
        }

        /// <summary>
        /// Attempts to purchase a character skin with KICK tokens
        /// </summary>
        public bool PurchaseCharacterSkin(string skinName, decimal cost)
        {
            if (RematchXTokenManager.Instance != null)
            {
                return RematchXTokenManager.Instance.PurchaseWithKick($"Character Skin: {skinName}", cost);
            }
            return false;
        }

        /// <summary>
        /// Attempts to purchase premium features with GOAL tokens
        /// </summary>
        public bool PurchasePremiumFeature(string featureName, decimal cost)
        {
            if (RematchXTokenManager.Instance != null)
            {
                return RematchXTokenManager.Instance.PurchaseWithGoal($"Premium Feature: {featureName}", cost);
            }
            return false;
        }

        /// <summary>
        /// Attempts to purchase a battle pass with GOAL tokens
        /// </summary>
        public bool PurchaseBattlePass(decimal cost)
        {
            if (RematchXTokenManager.Instance != null)
            {
                return RematchXTokenManager.Instance.PurchaseWithGoal("Battle Pass", cost);
            }
            return false;
        }

        #endregion

        #region Tournament Integration

        /// <summary>
        /// Registers player for a tournament with entry fee
        /// </summary>
        public bool RegisterForTournament(string tournamentName, decimal entryFee, bool useGoalTokens = false)
        {
            if (RematchXTokenManager.Instance != null)
            {
                bool success = useGoalTokens ? 
                    RematchXTokenManager.Instance.PurchaseWithGoal($"Tournament Entry: {tournamentName}", entryFee) :
                    RematchXTokenManager.Instance.PurchaseWithKick($"Tournament Entry: {tournamentName}", entryFee);

                if (success)
                {
                    Debug.Log($"Registered for tournament: {tournamentName}");
                }

                return success;
            }
            return false;
        }

        /// <summary>
        /// Awards tournament prize to player
        /// </summary>
        public void AwardTournamentPrize(decimal kickAmount, decimal goalAmount = 0)
        {
            if (RematchXTokenManager.Instance != null)
            {
                if (kickAmount > 0)
                {
                    RematchXTokenManager.Instance.AwardTournamentParticipation(kickAmount);
                    OnTokenRewardEarned?.Invoke(kickAmount);
                }

                if (goalAmount > 0)
                {
                    // Award GOAL tokens (would need to be implemented in token manager)
                    Debug.Log($"Tournament GOAL prize awarded: {goalAmount}");
                    OnTokenRewardEarned?.Invoke(goalAmount);
                }
            }
        }

        #endregion

        #region Data Persistence

        private void SaveDailyProgress()
        {
            PlayerPrefs.SetInt("DailyKills", currentDailyKills);
            PlayerPrefs.SetInt("DailyWins", currentDailyWins);
            PlayerPrefs.SetString("LastResetDate", lastResetDate.ToString("yyyy-MM-dd"));
            PlayerPrefs.Save();
        }

        private void LoadDailyProgress()
        {
            currentDailyKills = PlayerPrefs.GetInt("DailyKills", 0);
            currentDailyWins = PlayerPrefs.GetInt("DailyWins", 0);
            
            string lastResetStr = PlayerPrefs.GetString("LastResetDate", DateTime.Today.ToString("yyyy-MM-dd"));
            if (DateTime.TryParse(lastResetStr, out DateTime savedDate))
            {
                lastResetDate = savedDate;
            }
        }

        #endregion

        #region Event Handlers

        private void OnPurchaseComplete(string itemName)
        {
            Debug.Log($"Purchase completed: {itemName}");
        }

        private void OnInsufficientFunds(string message)
        {
            Debug.LogWarning($"Purchase failed: {message}");
        }

        #endregion

        #region Public Getters

        public int CurrentKills => currentKills;
        public int CurrentDeaths => currentDeaths;
        public bool IsInMatch => isInMatch;
        public int CurrentDailyKills => currentDailyKills;
        public int CurrentDailyWins => currentDailyWins;
        public int DailyKillsTarget => dailyKillsTarget;
        public int DailyWinsTarget => dailyWinsTarget;
        public float KillDeathRatio => currentDeaths > 0 ? (float)currentKills / currentDeaths : currentKills;

        #endregion

        #region Public Configuration

        /// <summary>
        /// Enables or disables automatic token rewards
        /// </summary>
        public void SetAutomaticRewards(bool enabled)
        {
            enableAutomaticRewards = enabled;
            Debug.Log($"Automatic rewards {(enabled ? "enabled" : "disabled")}");
        }

        /// <summary>
        /// Enables or disables match entry fees
        /// </summary>
        public void SetRequireEntryFee(bool required)
        {
            requireEntryFee = required;
            Debug.Log($"Match entry fee {(required ? "required" : "not required")}");
        }

        /// <summary>
        /// Updates daily challenge targets
        /// </summary>
        public void SetDailyChallengeTargets(int killsTarget, int winsTarget)
        {
            dailyKillsTarget = killsTarget;
            dailyWinsTarget = winsTarget;
            Debug.Log($"Daily challenge targets updated: {killsTarget} kills, {winsTarget} wins");
        }

        #endregion
    }
}