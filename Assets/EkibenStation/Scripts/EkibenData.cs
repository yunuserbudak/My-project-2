using System;
using System.Collections.Generic;
using UnityEngine;

namespace EkibenStation
{
    public enum FoodCategory
    {
        Rice,
        Main,
        Side1,
        Side2,
        Pickle
    }

    public enum CookingStationType
    {
        BoilingStove,    // Stove 1: Rice boiling pot
        IngredientStove, // Stove 2: Pan & simmering stove for other cooked ingredients
        CharcoalGrill,   // Shichirin charcoal grill for grilled meats/fish
        CuttingStation   // Manaita cutting board & knife for vegetables/pickles
    }

    public static class CookingStationMeta
    {
        public static string GetDisplayName(CookingStationType station)
        {
            return station switch
            {
                CookingStationType.BoilingStove => "Boiling Stove",
                CookingStationType.IngredientStove => "Ingredient Stove",
                CookingStationType.CharcoalGrill => "Charcoal Grill",
                CookingStationType.CuttingStation => "Cutting Station",
                _ => "Kitchen"
            };
        }

        public static string GetShortBadge(CookingStationType station)
        {
            return station switch
            {
                CookingStationType.BoilingStove => "BOIL",
                CookingStationType.IngredientStove => "STOVE",
                CookingStationType.CharcoalGrill => "GRILL",
                CookingStationType.CuttingStation => "CUT",
                _ => "COOK"
            };
        }

        public static string GetActionVerb(CookingStationType station)
        {
            return station switch
            {
                CookingStationType.BoilingStove => "BOIL",
                CookingStationType.IngredientStove => "SIMMER",
                CookingStationType.CharcoalGrill => "GRILL",
                CookingStationType.CuttingStation => "CHOP",
                _ => "COOK"
            };
        }

        public static Color GetStationColor(CookingStationType station)
        {
            return station switch
            {
                CookingStationType.BoilingStove => new Color(0.18f, 0.46f, 0.72f),
                CookingStationType.IngredientStove => new Color(0.82f, 0.44f, 0.14f),
                CookingStationType.CharcoalGrill => new Color(0.74f, 0.22f, 0.16f),
                CookingStationType.CuttingStation => new Color(0.22f, 0.56f, 0.30f),
                _ => new Color(0.70f, 0.40f, 0.18f)
            };
        }
    }

    [System.Serializable]
    public class FoodItem
    {
        public string id;
        public string nameEn;
        public string nameJp;
        public FoodCategory category;
        public CookingStationType cookingStation;
        public Color primaryColor;
        public Color secondaryColor;
        public string description;
        public int rawCostYen;
        public int batchYield;
        public float cookTimeSeconds;
        public float shelfLifeSeconds;

        public FoodItem(string id, string nameEn, string nameJp, FoodCategory category, Color primaryColor, Color secondaryColor, string description)
        {
            this.id = id;
            this.nameEn = nameEn;
            this.nameJp = nameJp;
            this.category = category;
            this.primaryColor = primaryColor;
            this.secondaryColor = secondaryColor;
            this.description = description;

            if (category == FoodCategory.Rice)
            {
                cookingStation = CookingStationType.BoilingStove;
            }
            else if (id == "main_chicken" || id == "main_salmon" || id == "main_gyutan" || id == "main_cod")
            {
                cookingStation = CookingStationType.CharcoalGrill;
            }
            else if (category == FoodCategory.Pickle || id == "side1_peas" || id == "side1_ikura" || id == "side2_lotus" || id == "side2_chili")
            {
                cookingStation = CookingStationType.CuttingStation;
            }
            else
            {
                cookingStation = CookingStationType.IngredientStove;
            }

            switch (category)
            {
                case FoodCategory.Rice:
                    rawCostYen = 120; batchYield = 4; cookTimeSeconds = 3.5f; shelfLifeSeconds = 75f;
                    break;
                case FoodCategory.Main:
                    rawCostYen = 280; batchYield = 3; cookTimeSeconds = 4.0f; shelfLifeSeconds = 60f;
                    break;
                case FoodCategory.Side1:
                    rawCostYen = 160; batchYield = 3; cookTimeSeconds = 3.0f; shelfLifeSeconds = 65f;
                    break;
                case FoodCategory.Side2:
                    rawCostYen = 140; batchYield = 3; cookTimeSeconds = 2.5f; shelfLifeSeconds = 70f;
                    break;
                default: // Pickle
                    rawCostYen = 100; batchYield = 4; cookTimeSeconds = 1.8f; shelfLifeSeconds = 95f;
                    break;
            }
        }
    }

    [System.Serializable]
    public class EkibenRecipe
    {
        public string id;
        public string nameEn;
        public string nameJp;
        public string region;
        public string associatedTrain;
        public int priceYen;
        public string riceId;
        public string mainId;
        public string side1Id;
        public string side2Id;
        public string pickleId;
        public Color wrapPaperColor;
        public string description;

        public EkibenRecipe(string id, string nameEn, string nameJp, string region, string associatedTrain, int priceYen,
            string riceId, string mainId, string side1Id, string side2Id, string pickleId, Color wrapPaperColor, string description)
        {
            this.id = id;
            this.nameEn = nameEn;
            this.nameJp = nameJp;
            this.region = region;
            this.associatedTrain = associatedTrain;
            this.priceYen = priceYen;
            this.riceId = riceId;
            this.mainId = mainId;
            this.side1Id = side1Id;
            this.side2Id = side2Id;
            this.pickleId = pickleId;
            this.wrapPaperColor = wrapPaperColor;
            this.description = description;
        }

        public bool Matches(PackedBento bento)
        {
            return bento.riceId == riceId &&
                   bento.mainId == mainId &&
                   bento.side1Id == side1Id &&
                   bento.side2Id == side2Id &&
                   bento.pickleId == pickleId;
        }

        public float CalculateAccuracy(PackedBento bento)
        {
            int matches = 0;
            if (bento.riceId == riceId) matches++;
            if (bento.mainId == mainId) matches++;
            if (bento.side1Id == side1Id) matches++;
            if (bento.side2Id == side2Id) matches++;
            if (bento.pickleId == pickleId) matches++;
            return matches / 5.0f;
        }
    }

    [System.Serializable]
    public class PackedBento
    {
        public string riceId = null;
        public string mainId = null;
        public string side1Id = null;
        public string side2Id = null;
        public string pickleId = null;
        public bool isWrapped = false;

        public bool IsComplete => !string.IsNullOrEmpty(riceId) &&
                                  !string.IsNullOrEmpty(mainId) &&
                                  !string.IsNullOrEmpty(side1Id) &&
                                  !string.IsNullOrEmpty(side2Id) &&
                                  !string.IsNullOrEmpty(pickleId);

        public void Clear()
        {
            riceId = null;
            mainId = null;
            side1Id = null;
            side2Id = null;
            pickleId = null;
            isWrapped = false;
        }

        public void SetSlot(FoodCategory category, string foodId)
        {
            switch (category)
            {
                case FoodCategory.Rice: riceId = foodId; break;
                case FoodCategory.Main: mainId = foodId; break;
                case FoodCategory.Side1: side1Id = foodId; break;
                case FoodCategory.Side2: side2Id = foodId; break;
                case FoodCategory.Pickle: pickleId = foodId; break;
            }
        }

        public string GetSlot(FoodCategory category)
        {
            return category switch
            {
                FoodCategory.Rice => riceId,
                FoodCategory.Main => mainId,
                FoodCategory.Side1 => side1Id,
                FoodCategory.Side2 => side2Id,
                FoodCategory.Pickle => pickleId,
                _ => null
            };
        }
    }

    [System.Serializable]
    public class TravelerCustomer
    {
        public string customerName;
        public string customerTitle;
        public string customerEmoji;
        public string quote;
        public EkibenRecipe recipe;
        public float timeLimitSeconds;
        public float remainingTime;
        public string trainLine;
        public string destination;
        public int platformNumber;
        public Color travelerColor;

        public bool IsExpired => remainingTime <= 0f;
    }

    public static class EkibenDatabase
    {
        public static readonly Dictionary<string, FoodItem> Foods = new()
        {
            // Rice
            { "rice_takikomi", new FoodItem("rice_takikomi", "Takikomi Rice", "炊き込みご飯", FoodCategory.Rice, new Color(0.86f, 0.74f, 0.58f), new Color(0.55f, 0.40f, 0.25f), "Savory seasoned rice cooked with dashi and seasonal bits.") },
            { "rice_white", new FoodItem("rice_white", "Sesame White Rice", "白米ごま塩", FoodCategory.Rice, new Color(0.96f, 0.96f, 0.94f), new Color(0.2f, 0.2f, 0.2f), "Steamed fluffy Niigata koshihikari topped with toasted black sesame.") },
            { "rice_barley", new FoodItem("rice_barley", "Mugimeshi (Barley)", "麦飯", FoodCategory.Rice, new Color(0.90f, 0.85f, 0.70f), new Color(0.6f, 0.5f, 0.35f), "Wholesome barley and pearl rice blend, perfect for Sendai gyutan.") },
            { "rice_chestnut", new FoodItem("rice_chestnut", "Chestnut Rice", "栗ご飯", FoodCategory.Rice, new Color(0.92f, 0.88f, 0.75f), new Color(0.85f, 0.65f, 0.25f), "Sweet golden chestnuts nestled in gently salted rice.") },

            // Mains
            { "main_chicken", new FoodItem("main_chicken", "Teriyaki Chicken", "照り焼きチキン", FoodCategory.Main, new Color(0.68f, 0.38f, 0.18f), new Color(0.40f, 0.20f, 0.10f), "Glazed succulent chicken thigh simmered in soy-mirin tare.") },
            { "main_salmon", new FoodItem("main_salmon", "Grilled Salmon", "焼き鮭", FoodCategory.Main, new Color(0.92f, 0.45f, 0.35f), new Color(0.98f, 0.75f, 0.65f), "Salt-grilled Hokkaido autumn salmon fillet with crisp skin.") },
            { "main_beef", new FoodItem("main_beef", "Sukiyaki Beef", "すき焼き牛", FoodCategory.Main, new Color(0.58f, 0.28f, 0.18f), new Color(0.75f, 0.55f, 0.40f), "Tender Shinshu beef simmered in sweet soy broth with green onions.") },
            { "main_gyutan", new FoodItem("main_gyutan", "Sendai Gyutan", "牛たん焼き", FoodCategory.Main, new Color(0.55f, 0.32f, 0.22f), new Color(0.70f, 0.45f, 0.35f), "Thick charcoal-grilled seasoned beef tongue slices.") },
            { "main_cod", new FoodItem("main_cod", "Saikyo Miso Cod", "銀鱈西京焼き", FoodCategory.Main, new Color(0.85f, 0.70f, 0.50f), new Color(0.95f, 0.90f, 0.80f), "Buttery black cod marinated in sweet Kyoto Saikyo white miso.") },

            // Side 1
            { "side1_tamago", new FoodItem("side1_tamago", "Tamagoyaki Omelet", "玉子焼き", FoodCategory.Side1, new Color(0.98f, 0.82f, 0.22f), new Color(0.95f, 0.70f, 0.15f), "Golden dashi-rolled omelet slices with gentle sweetness.") },
            { "side1_ikura", new FoodItem("side1_ikura", "Salmon Roe (Ikura)", "いくら醤油漬け", FoodCategory.Side1, new Color(0.98f, 0.32f, 0.12f), new Color(1.0f, 0.60f, 0.30f), "Glistening ruby red salmon roe cured in soy sauce.") },
            { "side1_shiitake", new FoodItem("side1_shiitake", "Braised Shiitake", "椎茸の甘煮", FoodCategory.Side1, new Color(0.35f, 0.22f, 0.15f), new Color(0.50f, 0.35f, 0.22f), "Plump forest shiitake caps simmered until sweet and savory.") },
            { "side1_tofu", new FoodItem("side1_tofu", "Braised Miso Tofu", "焼き豆腐", FoodCategory.Side1, new Color(0.85f, 0.75f, 0.60f), new Color(0.65f, 0.45f, 0.25f), "Firm grilled tofu infused with rich red miso flavor.") },
            { "side1_peas", new FoodItem("side1_peas", "Boiled Snap Peas", "スナップエンドウ", FoodCategory.Side1, new Color(0.35f, 0.75f, 0.25f), new Color(0.20f, 0.55f, 0.15f), "Crisp bright green snap peas seasoned with sea salt.") },

            // Side 2
            { "side2_lotus", new FoodItem("side2_lotus", "Lotus Root (Renkon)", "蓮根のきんぴら", FoodCategory.Side2, new Color(0.82f, 0.75f, 0.65f), new Color(0.60f, 0.45f, 0.30f), "Crispy kinpira lotus root wheels sautéed with sesame and chili.") },
            { "side2_kombu", new FoodItem("side2_kombu", "Sweet Kombu Roll", "昆布巻き", FoodCategory.Side2, new Color(0.18f, 0.28f, 0.18f), new Color(0.30f, 0.42f, 0.28f), "Tied rolls of Hokkaido kelp simmered in savory broth.") },
            { "side2_bamboo", new FoodItem("side2_bamboo", "Bamboo Shoots", "筍の土佐煮", FoodCategory.Side2, new Color(0.85f, 0.80f, 0.55f), new Color(0.70f, 0.60f, 0.35f), "Tender mountain bamboo shoots braised with bonito flakes.") },
            { "side2_chili", new FoodItem("side2_chili", "Miso Nanban Chili", "南蛮味噌漬け", FoodCategory.Side2, new Color(0.45f, 0.55f, 0.22f), new Color(0.30f, 0.40f, 0.15f), "Spicy Tohoku green chili peppers fermented in Sendai miso.") },
            { "side2_sweetpotato", new FoodItem("side2_sweetpotato", "Candied Sweet Potato", "大学芋", FoodCategory.Side2, new Color(0.92f, 0.65f, 0.20f), new Color(0.25f, 0.20f, 0.20f), "Golden roasted sweet potatoes glazed with dark honey and sesame.") },

            // Pickles
            { "pickle_ginger", new FoodItem("pickle_ginger", "Beni Shoga (Red Ginger)", "紅生姜", FoodCategory.Pickle, new Color(0.92f, 0.25f, 0.35f), new Color(0.75f, 0.15f, 0.25f), "Vibrant crimson pickled ginger shreds to refresh the palate.") },
            { "pickle_wasabi", new FoodItem("pickle_wasabi", "Wasabi Pickles", "わさび漬け", FoodCategory.Pickle, new Color(0.65f, 0.85f, 0.55f), new Color(0.40f, 0.65f, 0.35f), "Zesty crisp pickled stems with pungent sake lees.") },
            { "pickle_takuan", new FoodItem("pickle_takuan", "Takuan (Yellow Daikon)", "たくあん", FoodCategory.Pickle, new Color(0.95f, 0.85f, 0.15f), new Color(0.80f, 0.70f, 0.10f), "Crunchy sun-dried daikon radish pickled in rice bran.") },
            { "pickle_mustard", new FoodItem("pickle_mustard", "Pickled Mustard Greens", "高菜漬け", FoodCategory.Pickle, new Color(0.35f, 0.48f, 0.22f), new Color(0.25f, 0.35f, 0.15f), "Savory salted mustard greens with a rustic crunch.") },
            { "pickle_umeboshi", new FoodItem("pickle_umeboshi", "Red Shiso Umeboshi", "梅干し", FoodCategory.Pickle, new Color(0.85f, 0.20f, 0.22f), new Color(0.65f, 0.10f, 0.15f), "Sour and aromatic salted plum cured with purple shiso leaves.") }
        };

        public static readonly List<EkibenRecipe> Recipes = new()
        {
            new EkibenRecipe(
                "recipe_tokaido",
                "Tokaido Special Ekiben",
                "東海道新幹線弁当",
                "Tokaido (Tokyo - Osaka)",
                "Hikari Super Express No. 204",
                1150,
                "rice_takikomi",
                "main_chicken",
                "side1_tamago",
                "side2_lotus",
                "pickle_ginger",
                new Color(0.20f, 0.40f, 0.75f), // Shinkansen Blue
                "The legendary high-speed rail bento packed with dashi-seasoned rice, juicy teriyaki chicken, sweet tamagoyaki, and lotus root."
            ),
            new EkibenRecipe(
                "recipe_hokkaido",
                "Hokkaido Salmon & Ikura",
                "北海 鮭いくらめし",
                "Hokkaido (Hakodate - Sapporo)",
                "Hokuto Limited Express No. 11",
                1450,
                "rice_white",
                "main_salmon",
                "side1_ikura",
                "side2_kombu",
                "pickle_wasabi",
                new Color(0.85f, 0.30f, 0.22f), // Salmon Coral
                "A coastal treasure featuring grilled wild salmon, glistening soy-marinated ikura, braised kombu kelp, and crisp wasabi pickles."
            ),
            new EkibenRecipe(
                "recipe_shinshu",
                "Shinshu Mountain Beef Bento",
                "信州牛 すき焼き弁当",
                "Nagano / Shinshu Highlands",
                "Shinano Alpine Express",
                1350,
                "rice_white",
                "main_beef",
                "side1_shiitake",
                "side2_bamboo",
                "pickle_takuan",
                new Color(0.65f, 0.25f, 0.18f), // Autumn Russet
                "Succulent sukiyaki beef layered over hot rice with plump forest shiitake mushrooms, braised mountain bamboo shoots, and crunchy takuan."
            ),
            new EkibenRecipe(
                "recipe_sendai",
                "Sendai Charcoal Gyutan",
                "仙台 炭火焼き牛たん弁当",
                "Miyagi / Tohoku Region",
                "Hayabusa Shinkansen No. 17",
                1500,
                "rice_barley",
                "main_gyutan",
                "side1_tofu",
                "side2_chili",
                "pickle_mustard",
                new Color(0.35f, 0.50f, 0.35f), // Pine Green
                "Renowned charcoal-grilled Sendai beef tongue paired with healthy barley rice, savory miso tofu, nanban chili peppers, and mustard greens."
            ),
            new EkibenRecipe(
                "recipe_kyoto",
                "Kyoto Seasonal Garden Bento",
                "京都 雅の四季御膳",
                "Kansai (Kyoto / Nara)",
                "Miyakoji Rapid Express",
                1600,
                "rice_chestnut",
                "main_cod",
                "side1_peas",
                "side2_sweetpotato",
                "pickle_umeboshi",
                new Color(0.60f, 0.25f, 0.55f), // Imperial Purple
                "Refined imperial-style dining on the rails: golden chestnut rice, sweet Saikyo-grilled cod, snap peas, candied sweet potatoes, and sour shiso plum."
            )
        };

        public static readonly string[] TravelerNames = new[]
        {
            "Tanaka-san", "Yuki", "Conductor Sato", "Grandma Chiyo", "Kenji", "Professor Mori", "Aiko", "Tourist James"
        };

        public static readonly string[] TravelerTitles = new[]
        {
            "Hurried Salaryman", "Backpacker Traveler", "Station Master's Friend", "Nostalgic Elder", "High School Student", "Visiting Lecturer", "Photography Enthusiast", "Foreign Railfan"
        };

        public static readonly string[] TravelerEmojis = new[]
        {
            "👨‍💼", "🎒", "👨‍✈️", "👵", "🧑‍🎓", "👨‍🏫", "📸", "🤠"
        };

        public static readonly string[] TravelerQuotes = new[]
        {
            "Quick! My train leaves from Platform {platform} in a few moments!",
            "I've been dreaming of this regional bento all week! Please pack it nicely.",
            "Boarding starts right now! A warm meal for the rails would be wonderful.",
            "Reminds me of traveling with my spouse forty years ago on the old steam line.",
            "Heading to the inter-school tournament! Need plenty of energy!",
            "An authentic railway bento is the true cultural heart of Japanese rail travel."
        };
    }
}
