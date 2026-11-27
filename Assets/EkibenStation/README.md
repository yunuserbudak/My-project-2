# 🍱 Ekiben Station (駅弁ステーション) — Nostalgic Railway Bento Stall

> *"You run an Ekiben (train station bento) stall inside a bustling, nostalgic railway station, packing regional specialty lunchboxes for travelers before their train departs."*

---

## 🎮 Gameplay Overview

Travelers hurry to your platform stall with boarding tickets for express trains across Japan. Each customer has an authentic regional Ekiben request and a departure countdown. Assemble the 5 compartments of the lacquer bento box, wrap it in decorative washi paper with mizuhiki twine, and deliver it before the train whistle blows!

### 🚅 Regional Ekiben Menu & Train Lines

1. **東海道新幹線弁当 (Tokaido Special Ekiben)** — *Hikari Super Express No. 204 (Tokaido Line)* • **¥1,150**
   - **Rice:** Takikomi Seasoned Rice (炊き込みご飯)
   - **Main:** Teriyaki Chicken Thigh (照り焼きチキン)
   - **Side 1:** Sweet Tamagoyaki Rolled Omelet (玉子焼き)
   - **Side 2:** Kinpira Lotus Root (蓮根のきんぴら)
   - **Pickle:** Beni Shoga Red Pickled Ginger (紅生姜)

2. **北海 鮭いくらめし (Hokkaido Salmon & Ikura)** — *Hokuto Limited Express No. 11 (Hokkaido)* • **¥1,450**
   - **Rice:** Sesame White Rice (白米ごま塩)
   - **Main:** Salt-Grilled Salmon Fillet (焼き鮭)
   - **Side 1:** Glistening Soy-Cured Salmon Caviar (いくら醤油漬け)
   - **Side 2:** Sweet Simmered Kombu Kelp (昆布巻き)
   - **Pickle:** Pungent Wasabi Pickles (わさび漬け)

3. **信州牛 すき焼き弁当 (Shinshu Mountain Beef Bento)** — *Shinano Alpine Express (Nagano)* • **¥1,350**
   - **Rice:** Fluffy Steamed Rice (白米)
   - **Main:** Sukiyaki Sliced Beef with Scallions (すき焼き牛)
   - **Side 1:** Plump Braised Forest Shiitake (椎茸の甘煮)
   - **Side 2:** Mountain Bamboo Shoots (筍の土佐煮)
   - **Pickle:** Crunchy Golden Takuan Daikon (たくあん)

4. **仙台 炭火焼き牛たん弁当 (Sendai Charcoal Gyutan)** — *Hayabusa Shinkansen No. 17 (Tohoku)* • **¥1,500**
   - **Rice:** Mugimeshi Barley Rice (麦飯)
   - **Main:** Charcoal-Grilled Beef Tongue (牛たん焼き)
   - **Side 1:** Braised Miso Tofu (焼き豆腐)
   - **Side 2:** Spicy Nanban Miso Chili Peppers (南蛮味噌漬け)
   - **Pickle:** Salted Mustard Greens (高菜漬け)

5. **京都 雅の四季御膳 (Kyoto Seasonal Garden Bento)** — *Miyakoji Rapid Express (Kansai)* • **¥1,600**
   - **Rice:** Golden Chestnut Rice (栗ご飯)
   - **Main:** Saikyo White Miso Cod (銀鱈西京焼き)
   - **Side 1:** Sea Salt Boiled Snap Peas (スナップエンドウ)
   - **Side 2:** Candied Honey Sweet Potato (大学芋)
   - **Pickle:** Red Shiso Umeboshi Plum (梅干し)

---

## ⌨️ Controls & Hotkeys

| Action | Control / Hotkey |
|---|---|
| **Pick Ingredient** | Left-Click any card on the ingredient tray |
| **Wrap & Seal (包む)** | `W` or `Space` (or click button) |
| **Deliver to Traveler (お届け)** | `Enter` / `Return` (or click button) |
| **Reset Bento Box (破棄)** | `R` (or click button) |
| **Regional Recipe Guide** | `Tab` (or click 📖 Recipes button) |
| **Toggle Camera View** | `C` or `Right-Click` (swaps Counter & Platform view) |
| **Toggle Sound** | Click 🔊 in top bar |

---

## 🏗 Architecture & Code Structure

- [`EkibenData.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/EkibenData.cs): Food item database, regional recipes, customer dialogues, and bento scoring algorithms.
- [`StationEnvironment.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/StationEnvironment.cs): Procedural 3D Japanese station platform, steel tracks, vintage express train carriage, wooden cedar stall with cloth noren and glowing paper cho-chin lanterns.
- [`BentoVisualizer.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/BentoVisualizer.cs): 3D Urushi lacquer box with 5 compartments, procedural food models with bounce drop-in, washi wrapping paper, and golden mizuhiki twine.
- [`CustomerManager.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/CustomerManager.cs): Traveler customer flow, 3D character avatars, departure countdown timers, and sprint animations.
- [`EkibenGameManager.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/EkibenGameManager.cs): Core shift loop, Yen tracking, accuracy verification, and end-of-shift evaluation.
- [`ProceduralAudio.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/ProceduralAudio.cs): Synthesizes authentic Japanese station chime melodies, steam whistle, register bell, and packaging audio.
- [`EkibenUI.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/EkibenUI.cs): High-DPI responsive UI with timetable board, order checklist, ingredient trays, and modal dialogues.
- [`StationCameraController.cs`](file:///C:/Users/yunus/My%20project%20(2)/Assets/EkibenStation/Scripts/StationCameraController.cs): Handheld camera breathing sway and interactive view switching.
