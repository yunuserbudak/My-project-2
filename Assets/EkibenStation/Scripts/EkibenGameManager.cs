using System;
using UnityEngine;

namespace EkibenStation
{
    public enum GameShiftState
    {
        Title,
        Playing,
        ShiftSummary
    }

    public class EkibenGameManager : MonoBehaviour
    {
        public static EkibenGameManager Instance { get; private set; }

        [Header("Game Statistics")]
        public int totalRevenueYen = 2500;
        public int shiftEarnedYen = 0;
        public int shiftSpentYen = 0;
        public int successfulBentosServed = 0;
        public int missedTrainsCount = 0;
        public int currentDay = 1;
        public int combo = 0;
        public int bestCombo = 0;
        public float shiftDurationSeconds = 180f;
        public float remainingShiftTime = 180f;
        public GameShiftState currentState = GameShiftState.Playing;

        [Header("Active Packing State")]
        public PackedBento currentBento = new PackedBento();

        public Action<int> OnRevenueChanged;
        public Action<int, int> OnEarnedPopup; // totalEarned, comboBonus
        public Action<PackedBento> OnBentoChanged;
        public Action<string> OnNotification;
        public Action<GameShiftState> OnStateChanged;

        private bool isBusyTransitioning = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (CustomerManager.Instance != null)
            {
                CustomerManager.Instance.OnCustomerServed += HandleCustomerServed;
                CustomerManager.Instance.OnCustomerMissedTrain += HandleCustomerMissedTrain;
            }

            StartNewShift(1);
        }

        private void Update()
        {
            if (currentState == GameShiftState.Playing)
            {
                remainingShiftTime -= Time.deltaTime;
                if (remainingShiftTime <= 0f)
                {
                    EndShift();
                }
            }
        }

        public void StartNewShift(int day)
        {
            currentDay = day;
            remainingShiftTime = shiftDurationSeconds;
            currentState = GameShiftState.Playing;
            isBusyTransitioning = false;
            shiftEarnedYen = 0;
            shiftSpentYen = 0;
            if (day == 1 && totalRevenueYen < 2500) totalRevenueYen = 2500;
            currentBento.Clear();

            UpdateBentoVisuals();
            OnStateChanged?.Invoke(currentState);
            OnRevenueChanged?.Invoke(totalRevenueYen);

            if (CustomerManager.Instance != null && CustomerManager.Instance.CurrentCustomer == null)
                CustomerManager.Instance.SpawnNewCustomer();
            OnNotification?.Invoke($"Day {currentDay} Shift Started! Morning train rush begins.");
        }

        public void EndShift()
        {
            currentState = GameShiftState.ShiftSummary;
            OnStateChanged?.Invoke(currentState);
            ProceduralAudio.Instance?.PlaySuccess();
            OnNotification?.Invoke($"Shift Complete! Final earnings: ¥{totalRevenueYen:N0}");
        }

        public void Notify(string message) => OnNotification?.Invoke(message);

        public bool SpendYen(int amount)
        {
            if (amount <= 0) return true;
            if (totalRevenueYen < amount)
            {
                OnNotification?.Invoke($"Not enough Yen! Need ¥{amount:N0} (Have ¥{totalRevenueYen:N0}).");
                ProceduralAudio.Instance?.PlayError();
                return false;
            }
            totalRevenueYen -= amount;
            shiftSpentYen += amount;
            OnRevenueChanged?.Invoke(totalRevenueYen);
            return true;
        }

        public void AddEmergencyFunds(int amount)
        {
            if (amount <= 0) return;
            totalRevenueYen += amount;
            OnRevenueChanged?.Invoke(totalRevenueYen);
            ProceduralAudio.Instance?.PlayCashRegister();
            OnNotification?.Invoke($"Station Master emergency supply grant: +¥{amount:N0}!");
        }

        public bool AddFoodToBento(FoodItem food)
        {
            if (food == null || currentState != GameShiftState.Playing || isBusyTransitioning) return false;
            if (currentBento.isWrapped)
            {
                OnNotification?.Invoke("Bento is already wrapped! Serve it or reset to repack.");
                ProceduralAudio.Instance?.PlayError();
                return false;
            }

            if (currentBento.GetSlot(food.category) == food.id)
            {
                OnNotification?.Invoke($"{food.nameEn} is already in that compartment!");
                return false;
            }

            var kitchen = EkibenKitchenManager.Instance;
            if (kitchen != null)
            {
                if (!kitchen.HasFreshPortion(food.id))
                {
                    if (kitchen.GetSpoiledPortions(food.id) > 0)
                        OnNotification?.Invoke($"☠ {food.nameEn} spoiled! Toss it and cook a fresh batch.");
                    else if (kitchen.GetActiveCookingJob(food.id) != null)
                        OnNotification?.Invoke($"{food.nameEn} is still cooking! Wait for the timer.");
                    else if (kitchen.GetRawStock(food.id) > 0)
                        OnNotification?.Invoke($"No cooked {food.nameEn} ready! Click [COOK] on the card.");
                    else
                        OnNotification?.Invoke($"Out of {food.nameEn}! Buy raw ingredients in Market [M].");
                    ProceduralAudio.Instance?.PlayError();
                    return false;
                }

                kitchen.ConsumeFreshPortion(food.id);
            }

            currentBento.SetSlot(food.category, food.id);
            ProceduralAudio.Instance?.PlayFoodPlaced();

            EkibenRecipe targetRecipe = CustomerManager.Instance?.CurrentCustomer?.recipe;
            bool isMatch = IsFoodMatchingRecipe(food, targetRecipe);
            BentoVisualizer.Instance?.UpdateBento(currentBento, targetRecipe, food.category, isMatch);
            OnBentoChanged?.Invoke(currentBento);

            CustomerManager.Instance?.NotifyIngredientAdded();
            OnNotification?.Invoke($"Added {food.nameEn} ({food.nameJp}) to bento.");
            return true;
        }

        private bool IsFoodMatchingRecipe(FoodItem food, EkibenRecipe recipe)
        {
            if (recipe == null || food == null) return false;
            return food.category switch
            {
                FoodCategory.Rice => recipe.riceId == food.id,
                FoodCategory.Main => recipe.mainId == food.id,
                FoodCategory.Side1 => recipe.side1Id == food.id,
                FoodCategory.Side2 => recipe.side2Id == food.id,
                FoodCategory.Pickle => recipe.pickleId == food.id,
                _ => false
            };
        }

        public void WrapCurrentBento()
        {
            if (currentState != GameShiftState.Playing || isBusyTransitioning) return;

            if (!currentBento.IsComplete)
            {
                OnNotification?.Invoke("Cannot wrap yet! Fill Rice, Main, Side 1, Side 2, and Pickle.");
                ProceduralAudio.Instance?.PlayError();
                return;
            }

            if (currentBento.isWrapped) return;

            currentBento.isWrapped = true;
            ProceduralAudio.Instance?.PlayBentoWrapped();

            EkibenRecipe targetRecipe = CustomerManager.Instance?.CurrentCustomer?.recipe;
            BentoVisualizer.Instance?.UpdateBento(currentBento, targetRecipe);
            BentoVisualizer.Instance?.AnimateWrap(targetRecipe);
            OnBentoChanged?.Invoke(currentBento);
            OnNotification?.Invoke("Bento wrapped in decorative washi paper & stamped! Ready to serve.");
        }

        public void ResetCurrentBento()
        {
            if (currentState != GameShiftState.Playing || isBusyTransitioning) return;
            isBusyTransitioning = true;
            ProceduralAudio.Instance?.PlayFoodPlaced();

            if (BentoVisualizer.Instance != null)
            {
                BentoVisualizer.Instance.AnimateResetBox(() =>
                {
                    currentBento.Clear();
                    UpdateBentoVisuals();
                    isBusyTransitioning = false;
                });
            }
            else
            {
                currentBento.Clear();
                UpdateBentoVisuals();
                isBusyTransitioning = false;
            }

            OnNotification?.Invoke("Cleared bento box. Fresh box placed on the counter.");
        }

        public void ServeCurrentBento()
        {
            if (currentState != GameShiftState.Playing || isBusyTransitioning) return;

            if (CustomerManager.Instance?.CurrentCustomer == null)
            {
                OnNotification?.Invoke("No customer at the counter right now!");
                return;
            }

            if (!currentBento.isWrapped)
            {
                OnNotification?.Invoke("Please wrap the bento before serving to the traveler!");
                ProceduralAudio.Instance?.PlayError();
                return;
            }

            isBusyTransitioning = true;
            Vector3 handTarget = CustomerManager.Instance.GetCustomerHandWorldPosition();
            StationCameraController.Instance?.TriggerPunch(0.015f);

            if (BentoVisualizer.Instance != null)
            {
                BentoVisualizer.Instance.AnimateServeDeparture(handTarget, () =>
                {
                    CustomerManager.Instance.ServeCustomer(currentBento, (success, earned) =>
                    {
                        currentBento.Clear();
                        UpdateBentoVisuals();
                    });
                    isBusyTransitioning = false;
                });
            }
            else
            {
                CustomerManager.Instance.ServeCustomer(currentBento, (success, earned) =>
                {
                    currentBento.Clear();
                    UpdateBentoVisuals();
                });
                isBusyTransitioning = false;
            }
        }

        private void HandleCustomerServed(TravelerCustomer customer, bool success, int earnedYen)
        {
            if (!success)
            {
                OnRevenueChanged?.Invoke(totalRevenueYen);
                return;
            }

            if (earnedYen > 0)
            {
                combo++;
                if (combo > bestCombo) bestCombo = combo;
                int comboBonus = Mathf.Min(combo - 1, 5) * 50;
                int total = earnedYen + comboBonus;
                totalRevenueYen += total;
                shiftEarnedYen += total;
                successfulBentosServed++;
                ProceduralAudio.Instance?.PlayCashRegister();
                ProceduralAudio.Instance?.PlaySuccess();
                OnEarnedPopup?.Invoke(total, comboBonus);

                string bonusTxt = comboBonus > 0 ? $" (+¥{comboBonus} combo x{combo})" : "";
                OnNotification?.Invoke($"Served {customer.customerName}! Earned ¥{total:N0}{bonusTxt}");

                // Every 3rd served traveler triggers a train departure & fresh express arrival
                if (successfulBentosServed % 3 == 0)
                {
                    StationEnvironment.Instance?.TriggerTrainDepartureAndArrival();
                }
            }
            else
            {
                combo = 0;
                ProceduralAudio.Instance?.PlayError();
                OnNotification?.Invoke($"Oops! The ingredients didn't match what {customer.customerName} ordered.");
            }

            OnRevenueChanged?.Invoke(totalRevenueYen);
        }

        private void HandleCustomerMissedTrain(TravelerCustomer customer)
        {
            combo = 0;
            missedTrainsCount++;
            OnNotification?.Invoke($"Missed Train! {customer.trainLine} departed before order was packed!");
        }

        private void UpdateBentoVisuals()
        {
            EkibenRecipe targetRecipe = CustomerManager.Instance?.CurrentCustomer?.recipe;
            BentoVisualizer.Instance?.UpdateBento(currentBento, targetRecipe);
            OnBentoChanged?.Invoke(currentBento);
        }
    }
}
