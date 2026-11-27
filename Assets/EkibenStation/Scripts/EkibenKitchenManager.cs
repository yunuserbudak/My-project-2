using System;
using System.Collections.Generic;
using UnityEngine;

namespace EkibenStation
{
    [System.Serializable]
    public class CookingJob
    {
        public string foodId;
        public CookingStationType station;
        public float duration;
        public float elapsed;
        public int yieldPortions;

        public float Progress => Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
        public float RemainingSeconds => Mathf.Max(0f, duration - elapsed);
    }

    [System.Serializable]
    public class CookedBatch
    {
        public string foodId;
        public int initialPortions;
        public int remainingPortions;
        public float maxShelfLife;
        public float remainingFreshness;
        public bool isSpoiled;

        public float FreshnessRatio => Mathf.Clamp01(remainingFreshness / Mathf.Max(0.01f, maxShelfLife));
    }

    public class EkibenKitchenManager : MonoBehaviour
    {
        public static EkibenKitchenManager Instance { get; private set; }

        public const int StationCount = 4;
        public const int MaxCookingSlots = StationCount;

        public int batchesCookedCount = 0;
        public int spoiledPortionsCount = 0;

        private readonly Dictionary<string, int> rawStock = new();
        private readonly List<CookingJob> activeCookingJobs = new();
        private readonly List<CookedBatch> activeBatches = new();

        public IReadOnlyList<CookingJob> ActiveCookingJobs => activeCookingJobs;

        public Action OnKitchenChanged;
        public Action<FoodItem, int> OnBatchCooked;
        public Action<FoodItem, int> OnBatchSpoiled;

        private static readonly string[] StarterFoodIds =
        {
            "rice_white", "rice_takikomi",
            "main_chicken", "main_salmon",
            "side1_tamago", "side1_ikura",
            "side2_lotus", "side2_kombu",
            "pickle_ginger", "pickle_wasabi"
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResetForNewGame();
        }

        public void ResetForNewGame()
        {
            rawStock.Clear();
            activeCookingJobs.Clear();
            activeBatches.Clear();
            batchesCookedCount = 0;
            spoiledPortionsCount = 0;

            foreach (string id in EkibenDatabase.Foods.Keys)
                rawStock[id] = 3;

            foreach (string id in StarterFoodIds)
                AddStarterBatch(id, 2);

            OnKitchenChanged?.Invoke();
        }

        private void AddStarterBatch(string foodId, int portions)
        {
            if (!EkibenDatabase.Foods.TryGetValue(foodId, out var food)) return;
            activeBatches.Add(new CookedBatch
            {
                foodId = foodId,
                initialPortions = portions,
                remainingPortions = portions,
                maxShelfLife = food.shelfLifeSeconds,
                remainingFreshness = food.shelfLifeSeconds,
                isSpoiled = false
            });
        }

        public void EnsureStarterPortionsForRecipe(EkibenRecipe recipe)
        {
            if (recipe == null) return;
            string[] ids = { recipe.riceId, recipe.mainId, recipe.side1Id, recipe.side2Id, recipe.pickleId };
            bool addedAny = false;
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (GetFreshPortions(id) <= 0)
                {
                    AddStarterBatch(id, 2);
                    addedAny = true;
                }
            }
            if (addedAny)
                OnKitchenChanged?.Invoke();
        }

        private void Update()
        {
            if (EkibenGameManager.Instance != null && EkibenGameManager.Instance.currentState != GameShiftState.Playing)
                return;

            float dt = Time.deltaTime;
            bool structuralChange = false;

            // Advance batch cooking jobs
            for (int i = activeCookingJobs.Count - 1; i >= 0; i--)
            {
                CookingJob job = activeCookingJobs[i];
                job.elapsed += dt;
                if (job.elapsed >= job.duration)
                {
                    activeCookingJobs.RemoveAt(i);
                    CompleteCookingJob(job);
                    structuralChange = true;
                }
            }

            // Advance batch shelf life & detect spoilage
            for (int i = 0; i < activeBatches.Count; i++)
            {
                CookedBatch batch = activeBatches[i];
                if (batch.isSpoiled) continue;

                batch.remainingFreshness -= dt;
                if (batch.remainingFreshness <= 0f)
                {
                    batch.remainingFreshness = 0f;
                    batch.isSpoiled = true;
                    spoiledPortionsCount += batch.remainingPortions;
                    ProceduralAudio.Instance?.PlaySpoiled();

                    if (EkibenDatabase.Foods.TryGetValue(batch.foodId, out var food))
                    {
                        OnBatchSpoiled?.Invoke(food, batch.remainingPortions);
                        EkibenGameManager.Instance?.Notify($"⚠ Spoiled! {batch.remainingPortions}x {food.nameEn} went bad! Toss & cook fresh.");
                    }
                    structuralChange = true;
                }
            }

            if (structuralChange)
            {
                // Auto-clear spoiled batches if a fresh batch of the same dish already exists
                activeBatches.RemoveAll(b => b.isSpoiled && HasFreshPortion(b.foodId));
                OnKitchenChanged?.Invoke();
            }
        }

        private void CompleteCookingJob(CookingJob job)
        {
            if (!EkibenDatabase.Foods.TryGetValue(job.foodId, out var food)) return;

            activeBatches.RemoveAll(b => b.foodId == job.foodId && b.isSpoiled);
            activeBatches.Add(new CookedBatch
            {
                foodId = job.foodId,
                initialPortions = job.yieldPortions,
                remainingPortions = job.yieldPortions,
                maxShelfLife = food.shelfLifeSeconds,
                remainingFreshness = food.shelfLifeSeconds,
                isSpoiled = false
            });

            batchesCookedCount++;
            ProceduralAudio.Instance?.PlayCookDing();
            OnBatchCooked?.Invoke(food, job.yieldPortions);
            EkibenGameManager.Instance?.Notify($"Finished cooking {job.yieldPortions}x {food.nameEn}! Drag onto bento box.");
        }

        public int GetRawStock(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return 0;
            return rawStock.TryGetValue(foodId, out int count) ? count : 0;
        }

        public int GetFreshPortions(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return 0;
            int total = 0;
            for (int i = 0; i < activeBatches.Count; i++)
            {
                if (activeBatches[i].foodId == foodId && !activeBatches[i].isSpoiled)
                    total += activeBatches[i].remainingPortions;
            }
            return total;
        }

        public int GetSpoiledPortions(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return 0;
            int total = 0;
            for (int i = 0; i < activeBatches.Count; i++)
            {
                if (activeBatches[i].foodId == foodId && activeBatches[i].isSpoiled)
                    total += activeBatches[i].remainingPortions;
            }
            return total;
        }

        public CookedBatch GetOldestFreshBatch(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return null;
            CookedBatch oldest = null;
            for (int i = 0; i < activeBatches.Count; i++)
            {
                CookedBatch b = activeBatches[i];
                if (b.foodId == foodId && !b.isSpoiled && b.remainingPortions > 0)
                {
                    if (oldest == null || b.remainingFreshness < oldest.remainingFreshness)
                        oldest = b;
                }
            }
            return oldest;
        }

        public CookingJob GetActiveCookingJob(string foodId)
        {
            if (string.IsNullOrEmpty(foodId)) return null;
            for (int i = 0; i < activeCookingJobs.Count; i++)
            {
                if (activeCookingJobs[i].foodId == foodId)
                    return activeCookingJobs[i];
            }
            return null;
        }

        public CookingJob GetJobForStation(CookingStationType station)
        {
            for (int i = 0; i < activeCookingJobs.Count; i++)
            {
                if (activeCookingJobs[i].station == station)
                    return activeCookingJobs[i];
            }
            return null;
        }

        public bool IsStationBusy(CookingStationType station) => GetJobForStation(station) != null;

        public bool HasFreshPortion(string foodId) => GetFreshPortions(foodId) > 0;

        public bool BuyRawIngredient(string foodId, int packs = 1)
        {
            if (packs < 1 || !EkibenDatabase.Foods.TryGetValue(foodId, out var food)) return false;
            int cost = food.rawCostYen * packs;
            if (EkibenGameManager.Instance != null && !EkibenGameManager.Instance.SpendYen(cost))
                return false;

            rawStock[foodId] = GetRawStock(foodId) + packs;
            ProceduralAudio.Instance?.PlayCashRegister();
            EkibenGameManager.Instance?.Notify($"Bought {packs}x raw {food.nameEn} (-¥{cost:N0})");
            OnKitchenChanged?.Invoke();
            return true;
        }

        public bool BuyMissingForRecipe(EkibenRecipe recipe)
        {
            if (recipe == null) return false;
            string[] ids = { recipe.riceId, recipe.mainId, recipe.side1Id, recipe.side2Id, recipe.pickleId };
            List<string> toBuy = new();

            foreach (string id in ids)
            {
                if (GetRawStock(id) == 0 && GetFreshPortions(id) == 0 && GetActiveCookingJob(id) == null)
                    toBuy.Add(id);
            }

            if (toBuy.Count == 0)
            {
                foreach (string id in ids)
                {
                    if (GetRawStock(id) < 2)
                        toBuy.Add(id);
                }
            }

            if (toBuy.Count == 0)
            {
                EkibenGameManager.Instance?.Notify($"You already have plenty of ingredients for {recipe.nameEn}!");
                return false;
            }

            int totalCost = 0;
            foreach (string id in toBuy)
            {
                if (EkibenDatabase.Foods.TryGetValue(id, out var f))
                    totalCost += f.rawCostYen;
            }

            if (EkibenGameManager.Instance != null && !EkibenGameManager.Instance.SpendYen(totalCost))
                return false;

            foreach (string id in toBuy)
                rawStock[id] = GetRawStock(id) + 1;

            ProceduralAudio.Instance?.PlayCashRegister();
            EkibenGameManager.Instance?.Notify($"Stocked {toBuy.Count} ingredients for {recipe.nameEn} (-¥{totalCost:N0})!");
            OnKitchenChanged?.Invoke();
            return true;
        }

        public bool StartCookingBatch(string foodId)
        {
            if (!EkibenDatabase.Foods.TryGetValue(foodId, out var food)) return false;

            CookingStationType station = food.cookingStation;
            CookingJob existing = GetJobForStation(station);
            if (existing != null)
            {
                string busyName = EkibenDatabase.Foods.TryGetValue(existing.foodId, out var busyFood) ? busyFood.nameEn : "another batch";
                EkibenGameManager.Instance?.Notify($"{CookingStationMeta.GetDisplayName(station)} is busy with {busyName} ({existing.RemainingSeconds:0.#}s left)!");
                ProceduralAudio.Instance?.PlayError();
                return false;
            }

            if (GetRawStock(foodId) <= 0)
            {
                EkibenGameManager.Instance?.Notify($"No raw {food.nameEn} left! Buy more in Market [M].");
                ProceduralAudio.Instance?.PlayError();
                return false;
            }

            rawStock[foodId] = GetRawStock(foodId) - 1;
            activeBatches.RemoveAll(b => b.foodId == foodId && b.isSpoiled);

            activeCookingJobs.Add(new CookingJob
            {
                foodId = foodId,
                station = station,
                duration = food.cookTimeSeconds,
                elapsed = 0f,
                yieldPortions = food.batchYield
            });

            ProceduralAudio.Instance?.PlayStationStart(station);
            EkibenGameManager.Instance?.Notify($"{CookingStationMeta.GetActionVerb(station)}: {food.batchYield}x {food.nameEn} on {CookingStationMeta.GetDisplayName(station)} ({food.cookTimeSeconds:0.#}s)...");
            StationEnvironment.Instance?.PulseKitchenStation(station);
            OnKitchenChanged?.Invoke();
            return true;
        }

        public bool BoostStation(CookingStationType station, float secondsBoost = 0.65f)
        {
            CookingJob job = GetJobForStation(station);
            if (job == null) return false;

            job.elapsed += secondsBoost;
            ProceduralAudio.Instance?.PlayStationStart(station);
            StationEnvironment.Instance?.PulseKitchenStation(station);
            OnKitchenChanged?.Invoke();
            return true;
        }

        public bool ConsumeFreshPortion(string foodId)
        {
            CookedBatch oldest = GetOldestFreshBatch(foodId);
            if (oldest == null) return false;

            oldest.remainingPortions--;
            if (oldest.remainingPortions <= 0)
                activeBatches.Remove(oldest);

            OnKitchenChanged?.Invoke();
            return true;
        }

        public int TossSpoiledBatches(string foodId)
        {
            int tossedPortions = 0;
            for (int i = activeBatches.Count - 1; i >= 0; i--)
            {
                if (activeBatches[i].foodId == foodId && activeBatches[i].isSpoiled)
                {
                    tossedPortions += activeBatches[i].remainingPortions;
                    activeBatches.RemoveAt(i);
                }
            }

            if (tossedPortions > 0)
            {
                ProceduralAudio.Instance?.PlayFoodPlaced();
                if (EkibenDatabase.Foods.TryGetValue(foodId, out var food))
                    EkibenGameManager.Instance?.Notify($"Discarded {tossedPortions}x spoiled {food.nameEn}.");
                OnKitchenChanged?.Invoke();
            }
            return tossedPortions;
        }

        public bool CanUseEmergencyLoan()
        {
            if (EkibenGameManager.Instance == null || EkibenGameManager.Instance.totalRevenueYen >= 100)
                return false;
            if (activeCookingJobs.Count > 0)
                return false;

            foreach (string id in EkibenDatabase.Foods.Keys)
            {
                if (GetRawStock(id) > 0 || GetFreshPortions(id) > 0)
                    return false;
            }
            return true;
        }
    }
}
