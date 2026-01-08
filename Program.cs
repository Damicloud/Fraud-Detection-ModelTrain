using System;
using System.Collections.Generic;
using System.Linq;
using TransactionTracker_ConsoleApp;

namespace Oshodis_Internship_Project
{
    // Account information class
    public class Account
    {
        public string AccountNumber { get; set; }
        public string AccountName { get; set; }
        public string BankName { get; set; }
        public decimal Balance { get; set; }
        public string Country { get; set; }
        public decimal DailyLimit { get; set; }
        public decimal DailySpent { get; set; } = 0;
        public int KycLevel { get; set; } = 1; // Add KYC level to account
    }

    // Transaction class with proper account details
    public class Transaction
    {
        public decimal Amount { get; set; }
        public string Type { get; set; } = "TRANSFER";
        public Account SenderAccount { get; set; }
        public Account ReceiverAccount { get; set; }
        public int KycLevel { get; set; } = 1;
        public string CustomerId { get; set; } = "CUSTOMER_001";
        public DateTime When { get; set; } = DateTime.Now;
        public string TransactionId { get; set; }
        public string Status { get; set; } = "PENDING";
    }

    // Simple result class
    public class FraudResult
    {
        public bool IsFraud { get; set; }
        public float Confidence { get; set; }
        public float Probability { get; set; }
        public float Score { get; set; }
        public List<string> Reasons { get; set; } = new List<string>();
    }

    class Program
    {
        // Simple lookup tables - easy to understand
        private static Dictionary<string, float> transactionTypes = new Dictionary<string, float>
        {
            { "CASH_IN", 0 }, { "CASH_OUT", 1 }, { "PAYMENT", 3 },
            { "TRANSFER", 4 }, { "REMITTANCE", 5 }
        };

        private static Dictionary<string, float> countries = new Dictionary<string, float>
        {
            { "NIGERIA", 1 }, { "US", 2 }, { "UK", 3 }, { "CANADA", 4 },
            { "GHANA", 5 }, { "KENYA", 6 }, { "SOUTH AFRICA", 7 }, { "INDIA", 8 },
            { "UAE", 9 }, { "GERMANY", 10 }, { "FRANCE", 11 }, { "CHINA", 12 },
            { "UNKNOWN", 0 }
        };

        // Suspicious account numbers for blacklist check
        private static List<string> blacklistedAccounts = new List<string>
        {
            "0000000000", "1111111111", "9999999999", "1234567890"
        };

        private static List<Transaction> processedTransactions = new List<Transaction>();

        // Current user's account (simulated) - Now properly includes KYC level
        private static Account currentUserAccount = new Account
        {
            AccountNumber = "2024567890",
            AccountName = "John Doe",
            BankName = "IMTO Bank",
            Balance = 750000.00m,
            Country = "NIGERIA",
            KycLevel = 1, // Set the account's verified KYC level
            DailyLimit = GetDailyLimit(1) // Daily limit matches KYC level
        };

        static void Main(string[] args)
        {
            Console.WriteLine("=== IMTO Fraud Detection System ===");
            Console.WriteLine("Built by: Abdulraheem Oshodi (Engineering Intern)\n");
            Console.WriteLine($"[BANK] Welcome Back, {currentUserAccount.AccountName}!");
            Console.WriteLine($"[ACCOUNT] {currentUserAccount.AccountNumber} | [BALANCE] NGN {currentUserAccount.Balance:N2}");
            Console.WriteLine($"[COUNTRY] Based in {currentUserAccount.Country} | [KYC] {GetKYCLevelName(currentUserAccount.KycLevel)} Level");
            Console.WriteLine($"[DAILY LIMIT] NGN {currentUserAccount.DailyLimit:N2}\n");

            while (true)
            {
                ShowMenu();
                string choice = Console.ReadLine() ?? "5";

                if (choice == "1")
                    ProcessTransaction();
                else if (choice == "2")
                    ShowHistory();
                else if (choice == "3")
                    ShowStats();
                else if (choice == "4")
                    CheckDailyLimits();
                else if (choice == "5")
                    break;
                else
                    Console.WriteLine("[ERROR] Invalid Choice. Please Try Again.");
            }

            Console.WriteLine("[SYSTEM] Thank You For Using The IMTO Fraud Detection System!");
        }

        static void ShowMenu()
        {
            Console.WriteLine("\n--- MAIN MENU ---");
            Console.WriteLine("1. [TRANSFER] Initiate Money Transfer");
            Console.WriteLine("2. [HISTORY] View Transaction History");
            Console.WriteLine("3. [STATS] Show Account Statistics");
            Console.WriteLine("4. [LIMITS] Check Daily Limits");
            Console.WriteLine("5. [EXIT] Exit Application");
            Console.Write("\n[INPUT] Please Select An Option (1-5): ");
        }

        static void ProcessTransaction()
        {
            Console.WriteLine("\n=== INITIATE MONEY TRANSFER ===");

            try
            {
                // Get transaction details from user
                Transaction transaction = GetTransactionFromUser();

                // Validate transaction
                string validationError = ValidateTransaction(transaction);
                if (validationError != null)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"[ERROR] {validationError}");
                    Console.ResetColor();
                    return;
                }

                // Show confirmation screen
                if (!ShowTransactionConfirmation(transaction))
                {
                    Console.WriteLine("[CANCELLED] Transaction Cancelled By User.");
                    return;
                }

                // Convert to model format
                var modelInput = ConvertToModelInput(transaction);

                // Run fraud detection using your actual ML.NET model
                FraudResult result = CheckForFraud(modelInput, transaction);

                // Show results
                DisplayFraudResults(transaction, result);

                if (result.IsFraud)
                {
                    transaction.Status = "BLOCKED";
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("\n[BLOCKED] Transaction BLOCKED Due To Fraud Risk!");
                    Console.WriteLine("[HELP] Please Contact Customer Service For Assistance.");
                    Console.ResetColor();
                }
                else
                {
                    // Process the transaction
                    transaction.Status = "COMPLETED";
                    currentUserAccount.Balance -= transaction.Amount;
                    currentUserAccount.DailySpent += transaction.Amount;
                    processedTransactions.Add(transaction);

                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("\n[SUCCESS] Transaction Completed Successfully!");
                    Console.ResetColor();

                    // Show transaction receipt
                    ShowTransactionReceipt(transaction);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Model Prediction Failed: {ex.Message}");
                Console.WriteLine("[INFO] Please ensure the ML.NET model files are properly configured.");
            }
        }

        static Transaction GetTransactionFromUser()
        {
            var transaction = new Transaction();

            // Generate transaction ID
            transaction.TransactionId = "TXN" + DateTime.Now.ToString("yyyyMMddHHmmss");

            // Set sender account (current user)
            transaction.SenderAccount = currentUserAccount;

            // Get receiver account details
            Console.WriteLine("\n[RECEIVER] Please Enter Receiver's Details:");

            Console.Write("[ACCOUNT] Receiver Account Number: ");
            string receiverAccountNumber = Console.ReadLine() ?? "0987654321";

            Console.Write("[NAME] Receiver Full Name: ");
            string receiverName = Console.ReadLine() ?? "Jane Smith";

            Console.Write("[BANK] Receiver Bank Name: ");
            string receiverBank = Console.ReadLine() ?? "ABC Bank";

            // List available countries clearly
            Console.WriteLine("\n[COUNTRIES] Available Countries For Transfer:");
            Console.WriteLine("   * NIGERIA     * GHANA       * KENYA       * SOUTH AFRICA");
            Console.WriteLine("   * US          * UK          * CANADA      * GERMANY");
            Console.WriteLine("   * FRANCE      * INDIA       * UAE         * CHINA");
            Console.Write("\n[COUNTRY] Select Receiver Country: ");
            string receiverCountry = (Console.ReadLine() ?? "NIGERIA").ToUpper();

            transaction.ReceiverAccount = new Account
            {
                AccountNumber = receiverAccountNumber,
                AccountName = receiverName,
                BankName = receiverBank,
                Country = receiverCountry
            };

            // Amount
            decimal remainingLimit = currentUserAccount.DailyLimit - currentUserAccount.DailySpent;
            Console.Write($"\n[AMOUNT] Enter Amount To Send");
            Console.WriteLine($"  Available Balance: NGN {currentUserAccount.Balance:N2}");
            Console.WriteLine($"  Remaining Daily Limit: NGN {remainingLimit:N2}");
            Console.Write("  Amount: NGN ");
            string amountText = Console.ReadLine() ?? "1000";
            if (decimal.TryParse(amountText, out decimal amount) && amount > 0)
                transaction.Amount = amount;
            else
            {
                Console.WriteLine("[WARNING] Invalid Amount Entered. Using NGN 1000 As Default.");
                transaction.Amount = 1000;
            }

            // Transaction purpose (not geography-based)
            Console.WriteLine("\n[PURPOSE] Select Transaction Purpose:");
            Console.WriteLine("   1. [TRANSFER] Money Transfer (Send to Another Person)");
            Console.WriteLine("   2. [PAYMENT] Payment (For Goods/Services)");
            Console.Write("[CHOICE] Choose Option (1-2): ");

            string purposeChoice = Console.ReadLine() ?? "1";
            string basePurpose = "";
            if (purposeChoice == "1")
                basePurpose = "TRANSFER";
            else if (purposeChoice == "2")
                basePurpose = "PAYMENT";
            else
                basePurpose = "TRANSFER";

            // Auto-determine actual transaction type based on countries
            bool isInternational = transaction.SenderAccount.Country != receiverCountry;
            if (isInternational && basePurpose == "TRANSFER")
            {
                transaction.Type = "REMITTANCE"; // International transfer becomes remittance
                Console.WriteLine($"[AUTO] Detected International Transfer -> Set as REMITTANCE");
            }
            else
            {
                transaction.Type = basePurpose; // Domestic transfer or any payment stays as selected
                if (isInternational)
                    Console.WriteLine($"[AUTO] International {basePurpose} -> {basePurpose}");
                else
                    Console.WriteLine($"[AUTO] Domestic {basePurpose} -> {basePurpose}");
            }

            // Use the account's existing KYC level instead of asking user
            transaction.KycLevel = currentUserAccount.KycLevel;
            transaction.CustomerId = "CUST_" + currentUserAccount.AccountNumber.Substring(6);

            Console.WriteLine($"\n[KYC] Using Your Verified KYC Level: {GetKYCLevelName(currentUserAccount.KycLevel)} (Level {currentUserAccount.KycLevel})");

            return transaction;
        }

        // Simple validation method
        static string ValidateTransaction(Transaction transaction)
        {
            // Check balance
            if (currentUserAccount.Balance < transaction.Amount)
                return $"Insufficient Balance! Available: NGN {currentUserAccount.Balance:N2}";

            // Check daily limit
            decimal remainingLimit = currentUserAccount.DailyLimit - currentUserAccount.DailySpent;
            if (transaction.Amount > remainingLimit)
                return $"Daily Limit Exceeded! Remaining: NGN {remainingLimit:N2}";

            // Check country is valid
            if (!countries.ContainsKey(transaction.ReceiverAccount.Country))
                return "Invalid Country Selected. Please Choose From Available Countries.";

            // Blacklist check
            if (blacklistedAccounts.Contains(transaction.ReceiverAccount.AccountNumber))
                return "Receiver Account Is Blacklisted. Transaction Cannot Proceed.";

            // Check for minimum amount
            if (transaction.Amount < 100)
                return "Minimum Transaction Amount Is NGN 100.";

            return null; // No errors
        }

        // Transaction confirmation screen
        static bool ShowTransactionConfirmation(Transaction transaction)
        {
            Console.WriteLine("\n=== TRANSACTION CONFIRMATION ===");
            Console.WriteLine($"From: {transaction.SenderAccount.AccountName}");
            Console.WriteLine($"To: {transaction.ReceiverAccount.AccountName}");
            Console.WriteLine($"Bank: {transaction.ReceiverAccount.BankName}");
            Console.WriteLine($"Country: {transaction.ReceiverAccount.Country}");
            Console.WriteLine($"Amount: NGN {transaction.Amount:N2}");
            Console.WriteLine($"Type: {transaction.Type}");
            Console.WriteLine($"KYC Level: {GetKYCLevelName(transaction.KycLevel)}");
            Console.WriteLine($"Transaction ID: {transaction.TransactionId}");

            Console.Write("\n[CONFIRM] Proceed with this transaction? (Y/N): ");
            string confirm = Console.ReadLine()?.ToUpper() ?? "N";
            return confirm == "Y" || confirm == "YES";
        }

        // Transaction receipt
        static void ShowTransactionReceipt(Transaction transaction)
        {
            Console.WriteLine("\n" + new string('=', 50));
            Console.WriteLine("           TRANSACTION RECEIPT");
            Console.WriteLine(new string('=', 50));
            Console.WriteLine($"Transaction ID: {transaction.TransactionId}");
            Console.WriteLine($"Date & Time: {transaction.When:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine($"Amount: NGN {transaction.Amount:N2}");
            Console.WriteLine($"Status: {transaction.Status}");
            Console.WriteLine($"From: {transaction.SenderAccount.AccountName}");
            Console.WriteLine($"To: {transaction.ReceiverAccount.AccountName}");
            Console.WriteLine($"Bank: {transaction.ReceiverAccount.BankName}");
            Console.WriteLine($"Country: {transaction.ReceiverAccount.Country}");
            Console.WriteLine($"KYC Level: {GetKYCLevelName(transaction.KycLevel)}");
            Console.WriteLine($"New Balance: NGN {currentUserAccount.Balance:N2}");
            Console.WriteLine($"Daily Spent: NGN {currentUserAccount.DailySpent:N2}");
            Console.WriteLine(new string('=', 50));
            Console.WriteLine("[INFO] Keep This Receipt For Your Records");
        }

        // Get daily limit based on KYC level
        static decimal GetDailyLimit(int kycLevel)
        {
            if (kycLevel == 0) return 50000;   // Basic
            if (kycLevel == 1) return 200000;  // Standard  
            if (kycLevel == 2) return 500000;  // Premium
            return 50000; // Default
        }

        // Check daily limits
        static void CheckDailyLimits()
        {
            Console.WriteLine("\n=== DAILY TRANSACTION LIMITS ===");
            Console.WriteLine($"[USER] {currentUserAccount.AccountName}");
            Console.WriteLine($"[KYC] Current KYC Level: {GetKYCLevelName(currentUserAccount.KycLevel)}");
            Console.WriteLine($"[LIMIT] Daily Limit: NGN {currentUserAccount.DailyLimit:N2}");
            Console.WriteLine($"[SPENT] Amount Spent Today: NGN {currentUserAccount.DailySpent:N2}");
            Console.WriteLine($"[REMAINING] Remaining Limit: NGN {(currentUserAccount.DailyLimit - currentUserAccount.DailySpent):N2}");

            Console.WriteLine("\n[LIMITS] KYC Level Limits:");
            Console.WriteLine("  * Basic (KYC 0): NGN 50,000 daily");
            Console.WriteLine("  * Standard (KYC 1): NGN 200,000 daily");
            Console.WriteLine("  * Premium (KYC 2): NGN 500,000 daily");
        }

        static string GetKYCLevelName(int level)
        {
            if (level == 0) return "Basic";
            if (level == 1) return "Standard";
            if (level == 2) return "Premium";
            return "Standard";
        }

        // Convert to your actual model's input format
        static TransactionTracker.ModelInput ConvertToModelInput(Transaction transaction)
        {
            // Convert transaction to what your ML model expects
            float amount = (float)transaction.Amount;
            float amountLog = (float)Math.Log((double)transaction.Amount);

            // Encode transaction type
            float typeEncoded = 4; // Default to TRANSFER
            if (transactionTypes.ContainsKey(transaction.Type))
                typeEncoded = transactionTypes[transaction.Type];

            // Encode countries
            float senderEncoded = 1; // Default to NIGERIA
            if (countries.ContainsKey(transaction.SenderAccount.Country))
                senderEncoded = countries[transaction.SenderAccount.Country];

            // Calculate some features
            int hour = transaction.When.Hour;
            int dayOfWeek = (int)transaction.When.DayOfWeek;
            float isWeekend = (dayOfWeek == 0 || dayOfWeek == 6) ? 1f : 0f;
            float isNight = (hour < 6 || hour > 22) ? 1f : 0f;
            float isLargeAmount = (transaction.Amount > 50000) ? 1f : 0f;
            float isInternational = (transaction.SenderAccount.Country != transaction.ReceiverAccount.Country) ? 1f : 0f;

            // Simple risk calculation
            float riskScore = CalculateSimpleRisk(transaction);

            // Return your actual model's input format
            return new TransactionTracker.ModelInput
            {
                Amount = amount,
                Amount_log = amountLog,
                Type_encoded = typeEncoded,
                Customer_state_encoded = 1, // Simplified
                Sender_country_encoded = senderEncoded,
                Exchange_rate = 1.0f,
                Kyc_level_encoded = transaction.KycLevel,
                Hour = hour,
                Day_of_week = dayOfWeek,
                Is_weekend = isWeekend,
                Is_night = isNight,
                Is_large_amount = isLargeAmount,
                Is_international = isInternational,
                Risk_score = riskScore
                // Note: Is_fraud is not set as it's the target variable we're predicting
            };
        }

        static float CalculateSimpleRisk(Transaction transaction)
        {
            float risk = 0.1f; // Base risk

            // Large amounts are riskier
            if (transaction.Amount > 100000) risk += 0.4f;
            else if (transaction.Amount > 50000) risk += 0.3f;
            else if (transaction.Amount > 20000) risk += 0.2f;

            // Night transactions are riskier
            if (transaction.When.Hour < 6 || transaction.When.Hour > 22) risk += 0.15f;

            // Weekend transactions slightly riskier
            int dayOfWeek = (int)transaction.When.DayOfWeek;
            if (dayOfWeek == 0 || dayOfWeek == 6) risk += 0.05f;

            // International transfers are riskier
            if (transaction.SenderAccount.Country != transaction.ReceiverAccount.Country) risk += 0.25f;

            // Low KYC is riskier
            if (transaction.KycLevel == 0) risk += 0.3f;
            else if (transaction.KycLevel == 1) risk += 0.1f;

            // Check for velocity (multiple transactions)
            int recentTransactions = CountRecentTransactions(60); // Last hour
            if (recentTransactions > 3) risk += 0.2f;

            // Blacklisted account adds risk
            if (blacklistedAccounts.Contains(transaction.ReceiverAccount.AccountNumber))
                risk += 0.5f;

            // Make sure risk is between 0 and 1
            if (risk > 1.0f) risk = 1.0f;

            return risk;
        }

        // Count recent transactions for velocity check
        static int CountRecentTransactions(int minutes)
        {
            DateTime cutoffTime = DateTime.Now.AddMinutes(-minutes);
            return processedTransactions.Count(t => t.When >= cutoffTime && t.Status == "COMPLETED");
        }

        // Use your actual ML.NET model for fraud detection
        static FraudResult CheckForFraud(TransactionTracker.ModelInput modelInput, Transaction transaction)
        {
            try
            {
                // Use your actual trained ML.NET model
                var prediction = TransactionTracker.Predict(modelInput);

                var result = new FraudResult
                {
                    IsFraud = prediction.PredictedLabel,
                    Probability = prediction.Probability,
                    Score = prediction.Score,
                    // Use the probability as confidence (already normalized 0-1)
                    Confidence = prediction.Probability
                };

                // Add reasons why it might be fraud based on input features
                if (modelInput.Is_large_amount == 1)
                    result.Reasons.Add("Large Transaction Amount");
                if (modelInput.Is_international == 1)
                    result.Reasons.Add("International Transfer");
                if (modelInput.Is_night == 1)
                    result.Reasons.Add("Night-Time Transaction");
                if (modelInput.Is_weekend == 1)
                    result.Reasons.Add("Weekend Transaction");
                if (modelInput.Kyc_level_encoded == 0)
                    result.Reasons.Add("Basic KYC Verification Only");
                if (modelInput.Risk_score > 0.5f)
                    result.Reasons.Add("High Calculated Risk Score");
                if (blacklistedAccounts.Contains(transaction.ReceiverAccount.AccountNumber))
                    result.Reasons.Add("Receiver Account Is Blacklisted");
                if (CountRecentTransactions(60) > 3)
                    result.Reasons.Add("Multiple Recent Transactions (Velocity Check)");

                return result;
            }
            catch (Exception ex)
            {
                // If model prediction fails, create a fallback result
                Console.WriteLine($"[WARNING] ML Model Error: {ex.Message}");
                return new FraudResult
                {
                    IsFraud = false,
                    Confidence = 0.0f,
                    Probability = 0.0f,
                    Score = 0.0f,
                    Reasons = new List<string> { "Model prediction failed - using fallback" }
                };
            }
        }

        static void DisplayFraudResults(Transaction transaction, FraudResult result)
        {
            Console.WriteLine("\n" + new string('=', 60));
            Console.WriteLine("FRAUD DETECTION RESULT");
            Console.WriteLine(new string('=', 60));

            Console.WriteLine($"Transaction ID: {transaction.TransactionId}");
            Console.WriteLine($"Amount: NGN {transaction.Amount:N2}");
            Console.WriteLine($"Type: {transaction.Type}");
            Console.WriteLine($"From: {transaction.SenderAccount.AccountName} ({transaction.SenderAccount.AccountNumber})");
            Console.WriteLine($"To: {transaction.ReceiverAccount.AccountName} ({transaction.ReceiverAccount.AccountNumber})");
            Console.WriteLine($"To Bank: {transaction.ReceiverAccount.BankName}");
            Console.WriteLine($"Route: {transaction.SenderAccount.Country} -> {transaction.ReceiverAccount.Country}");
            Console.WriteLine($"Time: {transaction.When:yyyy-MM-dd HH:mm:ss}");

            Console.WriteLine("\n--- ML.NET MODEL FRAUD ASSESSMENT ---");

            if (result.IsFraud)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("[WARNING] POTENTIAL FRAUD DETECTED!");
                Console.WriteLine("Action Required: Transaction Will Be Blocked");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("[APPROVED] Transaction Appears Legitimate");
                Console.WriteLine("Status: Approved For Processing");
            }

            Console.ResetColor();

            // Display the actual ML.NET model results
            Console.WriteLine($"ML Model Probability: {result.Probability:P2}");
            Console.WriteLine($"ML Model Score: {result.Score:F4}");
            Console.WriteLine($"Confidence Level: {result.Confidence:P2}");

            if (result.Reasons.Count > 0)
            {
                Console.WriteLine("\nRisk Factors Identified:");
                for (int i = 0; i < result.Reasons.Count; i++)
                {
                    Console.WriteLine($"  * {result.Reasons[i]}");
                }
            }

            Console.WriteLine(new string('=', 60));
        }

        static void ShowHistory()
        {
            Console.WriteLine("\n=== TRANSACTION HISTORY ===");

            if (processedTransactions.Count == 0)
            {
                Console.WriteLine("[EMPTY] No Transactions Completed Yet.");
                Console.WriteLine("[INFO] Use 'Initiate Money Transfer' Option To Start Making Transactions!");
                return;
            }

            Console.WriteLine($"[COUNT] Total Completed Transactions: {processedTransactions.Count}\n");

            // Show all transactions (or last 10 if too many)
            int start = Math.Max(0, processedTransactions.Count - 10);
            for (int i = start; i < processedTransactions.Count; i++)
            {
                var txn = processedTransactions[i];
                Console.WriteLine($"[{i + 1}] {txn.TransactionId} - [{txn.Status}]");
                Console.WriteLine($"     [AMOUNT] NGN{txn.Amount:N2} -> {txn.ReceiverAccount.AccountName}");
                Console.WriteLine($"     [BANK] {txn.ReceiverAccount.BankName} | [COUNTRY] {txn.ReceiverAccount.Country}");
                Console.WriteLine($"     [DATE] {txn.When:yyyy-MM-dd HH:mm} | [TYPE] {txn.Type}");
                Console.WriteLine();
            }
        }

        static void ShowStats()
        {
            Console.WriteLine("\n=== ACCOUNT & TRANSACTION STATISTICS ===");
            Console.WriteLine($"[USER] Account Holder: {currentUserAccount.AccountName}");
            Console.WriteLine($"[BALANCE] Current Balance: NGN {currentUserAccount.Balance:N2}");
            Console.WriteLine($"[COUNTRY] Based In: {currentUserAccount.Country}");
            Console.WriteLine($"[KYC] Verification Level: {GetKYCLevelName(currentUserAccount.KycLevel)}");
            Console.WriteLine($"[DAILY] Daily Spent: NGN {currentUserAccount.DailySpent:N2} / NGN {currentUserAccount.DailyLimit:N2}");

            if (processedTransactions.Count == 0)
            {
                Console.WriteLine("[EMPTY] No Completed Transactions To Analyze Yet.");
                Console.WriteLine("[INFO] Start Sending Money To See Your Transaction Statistics!");
                return;
            }

            // Calculate statistics
            var completedTransactions = processedTransactions.Where(t => t.Status == "COMPLETED").ToList();
            var blockedTransactions = processedTransactions.Where(t => t.Status == "BLOCKED").ToList();

            int totalTransactions = completedTransactions.Count;
            int largeTransactions = 0;
            int internationalTransactions = 0;
            decimal totalSent = 0;
            decimal largestTransaction = 0;

            foreach (var txn in completedTransactions)
            {
                totalSent += txn.Amount;

                if (txn.Amount > largestTransaction)
                    largestTransaction = txn.Amount;

                if (txn.Amount > 50000)
                    largeTransactions++;

                if (txn.SenderAccount.Country != txn.ReceiverAccount.Country)
                    internationalTransactions++;
            }

            Console.WriteLine($"\n[COMPLETED] Successful Transactions: {totalTransactions}");
            Console.WriteLine($"[BLOCKED] Blocked Transactions: {blockedTransactions.Count}");
            Console.WriteLine($"[SENT] Total Amount Sent: NGN{totalSent:N2}");
            if (totalTransactions > 0)
            {
                Console.WriteLine($"[AVERAGE] Average Transaction: NGN{totalSent / totalTransactions:N2}");
                Console.WriteLine($"[LARGEST] Largest Transaction: NGN{largestTransaction:N2}");
            }
            Console.WriteLine($"[HIGH-VALUE] Large Transactions (>NGN 50K): {largeTransactions}");
            Console.WriteLine($"[INTERNATIONAL] International Transfers: {internationalTransactions}");
        }
    }
}