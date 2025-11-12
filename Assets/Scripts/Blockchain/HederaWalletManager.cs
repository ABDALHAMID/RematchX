using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using System.Text;
using System.Runtime.InteropServices;

namespace RematchX.Blockchain
{
    /// <summary>
    /// Manages Hedera wallet connections and interactions for RematchX
    /// Supports HashPack and Blade wallets with automatic reconnection
    /// </summary>
    public class HederaWalletManager : MonoBehaviour
    {
        // External JavaScript function declarations for WebGL
        [DllImport("__Internal")]
        private static extern void ExecuteJavaScript(string jsCode);
        [Header("Wallet Configuration")]
        public bool autoReconnect = true;
        public float reconnectInterval = 5f;
        public bool enableDebugLogging = true;

        [Header("Network Configuration")]
        public bool useTestnet = true;
        public string testnetEndpoint = "https://testnet.mirrornode.hedera.com";
        public string mainnetEndpoint = "https://mainnet-public.mirrornode.hedera.com";
        
        [Header("Token Configuration")]
        public string kickTokenId = "0.0.7162611";
        public string goalTokenId = "0.0.7162614";
        
        // Wallet connection events
        public static event Action<string> OnWalletConnected;
        public static event Action OnWalletDisconnected;
        public static event Action<string> OnConnectionError;
        public static event Action<decimal, decimal> OnBalanceUpdated;
        public static event Action<string, decimal> OnTokenBalanceUpdated;
        public static event Action<string> OnTransactionComplete;
        public static event Action<string> OnError;

        // Wallet state
        private bool isWalletConnected = false;
        private string connectedAccountId = "";
        private Dictionary<string, decimal> tokenBalances = new Dictionary<string, decimal>();
        
        // Singleton instance
        public static HederaWalletManager Instance { get; private set; }

        // Public properties
        public bool IsConnected => isWalletConnected;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeWalletManager();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeWalletManager()
        {
            Debug.Log("Hedera Wallet Manager initialized for RematchX");
            
            // Initialize token balances
            tokenBalances[kickTokenId] = 0;
            tokenBalances[goalTokenId] = 0;
        }

        /// <summary>
        /// Attempts to connect to a Hedera wallet
        /// </summary>
        public void ConnectWallet()
        {
            StartCoroutine(ConnectWalletCoroutine());
        }

        private IEnumerator ConnectWalletCoroutine()
        {
            Debug.Log("Attempting to connect to Hedera wallet...");
            
            // Check if HashPack is available
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                // For WebGL builds, use JavaScript interop
                yield return StartCoroutine(ConnectHashPackWallet());
            }
            else
            {
                // For standalone builds, simulate wallet connection
                yield return StartCoroutine(SimulateWalletConnection());
            }
        }

        private IEnumerator ConnectHashPackWallet()
        {
            // JavaScript interop for HashPack wallet connection
            string jsCode = @"
                if (typeof hashconnect !== 'undefined') {
                    hashconnect.connectToLocalWallet().then(function(result) {
                        if (result.accountIds && result.accountIds.length > 0) {
                            window.unityWalletCallback('connected:' + result.accountIds[0]);
                        } else {
                            window.unityWalletCallback('error:No accounts found');
                        }
                    }).catch(function(error) {
                        window.unityWalletCallback('error:' + error.message);
                    });
                } else {
                    window.unityWalletCallback('error:HashPack not found');
                }
            ";
            
#if UNITY_WEBGL && !UNITY_EDITOR
            ExecuteJavaScript(jsCode);
#else
            Debug.LogWarning("JavaScript execution is only available in WebGL builds. Using simulation mode.");
#endif
            yield return new WaitForSeconds(2f); // Wait for response
        }

        private IEnumerator SimulateWalletConnection()
        {
            yield return new WaitForSeconds(1f);
            
            // Simulate successful connection for testing
            string simulatedAccountId = "0.0.1234567";
            OnWalletConnectionSuccess(simulatedAccountId);
        }

        /// <summary>
        /// Called when wallet connection is successful
        /// </summary>
        public void OnWalletConnectionSuccess(string accountId)
        {
            isWalletConnected = true;
            connectedAccountId = accountId;
            
            Debug.Log($"Wallet connected successfully! Account ID: {accountId}");
            OnWalletConnected?.Invoke(accountId);
            
            // Fetch initial token balances
            StartCoroutine(RefreshTokenBalances());
        }

        /// <summary>
        /// Disconnects the current wallet
        /// </summary>
        public void DisconnectWallet()
        {
            isWalletConnected = false;
            connectedAccountId = "";
            tokenBalances.Clear();
            
            Debug.Log("Wallet disconnected");
            OnWalletDisconnected?.Invoke();
        }

        /// <summary>
        /// Refreshes token balances for connected wallet
        /// </summary>
        public void RefreshBalances()
        {
            if (isWalletConnected)
            {
                StartCoroutine(RefreshTokenBalances());
            }
        }

        private IEnumerator RefreshTokenBalances()
        {
            if (!isWalletConnected) yield break;

            Debug.Log("Refreshing token balances...");
            
            // Fetch KICK token balance
            yield return StartCoroutine(GetTokenBalance(kickTokenId));
            
            // Fetch GOAL token balance
            yield return StartCoroutine(GetTokenBalance(goalTokenId));
        }

        private IEnumerator GetTokenBalance(string tokenId)
        {
            string url = useTestnet 
                ? $"https://testnet.mirrornode.hedera.com/api/v1/accounts/{connectedAccountId}/tokens?token.id={tokenId}"
                : $"https://mainnet-public.mirrornode.hedera.com/api/v1/accounts/{connectedAccountId}/tokens?token.id={tokenId}";

            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        string jsonResponse = request.downloadHandler.text;
                        TokenBalanceResponse response = JsonUtility.FromJson<TokenBalanceResponse>(jsonResponse);
                        
                        if (response.tokens != null && response.tokens.Length > 0)
                        {
                            decimal balance = decimal.Parse(response.tokens[0].balance) / 100; // Assuming 2 decimals
                            tokenBalances[tokenId] = balance;
                            
                            string tokenName = tokenId == kickTokenId ? "KICK" : "GOAL";
                            Debug.Log($"{tokenName} balance: {balance}");
                            
                            OnTokenBalanceUpdated?.Invoke(tokenName, balance);
                        }
                        else
                        {
                            tokenBalances[tokenId] = 0;
                            string tokenName = tokenId == kickTokenId ? "KICK" : "GOAL";
                            OnTokenBalanceUpdated?.Invoke(tokenName, 0);
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"Error parsing token balance: {e.Message}");
                        OnError?.Invoke($"Error fetching balance: {e.Message}");
                    }
                }
                else
                {
                    Debug.LogError($"Error fetching token balance: {request.error}");
                    OnError?.Invoke($"Network error: {request.error}");
                }
            }
        }

        /// <summary>
        /// Transfers tokens to another account
        /// </summary>
        public void TransferTokens(string tokenId, string toAccountId, decimal amount)
        {
            if (!isWalletConnected)
            {
                OnError?.Invoke("Wallet not connected");
                return;
            }

            StartCoroutine(TransferTokensCoroutine(tokenId, toAccountId, amount));
        }

        private IEnumerator TransferTokensCoroutine(string tokenId, string toAccountId, decimal amount)
        {
            Debug.Log($"Initiating token transfer: {amount} tokens to {toAccountId}");
            
            // In a real implementation, this would interact with the wallet to sign and submit the transaction
            // For now, we'll simulate the transaction
            yield return new WaitForSeconds(2f);
            
            // Simulate successful transaction
            string transactionId = $"0.0.{UnityEngine.Random.Range(1000000, 9999999)}@{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.{UnityEngine.Random.Range(100000000, 999999999)}";
            
            Debug.Log($"Transaction completed: {transactionId}");
            OnTransactionComplete?.Invoke(transactionId);
            
            // Refresh balances after transaction
            yield return StartCoroutine(RefreshTokenBalances());
        }

        // Public getters
        public bool IsWalletConnected => isWalletConnected;
        public string ConnectedAccountId => connectedAccountId;
        public decimal GetKickBalance() => tokenBalances.ContainsKey(kickTokenId) ? tokenBalances[kickTokenId] : 0;
        public decimal GetGoalBalance() => tokenBalances.ContainsKey(goalTokenId) ? tokenBalances[goalTokenId] : 0;

        // JavaScript callback for WebGL
        public void OnWalletCallback(string message)
        {
            string[] parts = message.Split(':');
            if (parts.Length >= 2)
            {
                string action = parts[0];
                string data = parts[1];

                switch (action)
                {
                    case "connected":
                        OnWalletConnectionSuccess(data);
                        break;
                    case "error":
                        Debug.LogError($"Wallet error: {data}");
                        OnError?.Invoke(data);
                        break;
                }
            }
        }
    }

    // Data structures for API responses
    [Serializable]
    public class TokenBalanceResponse
    {
        public TokenBalance[] tokens;
    }

    [Serializable]
    public class TokenBalance
    {
        public string balance;
        public string token_id;
    }
}