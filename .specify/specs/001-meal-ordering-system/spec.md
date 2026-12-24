# Feature Spec: Meal Ordering & Smart Food Recommendation System

## Overview
Dual-role company canteen & external customer meal pre-order system with rule-based dietary/allergy recommendations, kitchen cooking summaries, and QR code check-in.

---

## Part A – Admin & Kitchen Operations
1. **Authentication & Account Management**
   - Admin / Kitchen login & logout, RBAC (`ADMIN`, `KITCHEN`).
   - Create Employee (`EmployeeId`, `Department`) and Kitchen accounts; activate/deactivate accounts; view external customer list.
2. **Food Master & Daily Menu Management**
   - CRUD for `TblFoods`: Name, Category (`BREAKFAST`/`LUNCH`), ImageUrl, Ingredients, MeatType, IsVegetarian, IsHalal, Spice/Oil/Salt/Sugar levels, ExternalPrice, IsSubstituteDefault, IsActive, and `TblFoodAllergens`.
   - Daily/Upcoming menus (`TblDailyMenus`, `TblDailyMenuItems`): assign `MAIN` and `SUBSTITUTE` dishes, set `CutoffTime`, publish menus.
3. **Kitchen Daily Cooking Summary & Export**
   - Filter by Date and MealType (`BREAKFAST`/`LUNCH`).
   - Aggregate Employee vs. External Customer quantities and total quantities; show Main vs. Substitute dishes and substitute notes.
   - Export summary to Excel / CSV.
4. **Live QR Code Verification & Meal Check-in**
   - Scan QR via webcam/phone camera or manual `OrderCode` entry.
   - Validate invalid, cancelled, or duplicate scans; confirm Employee pickup; verify External Customer payment (`CASH`/`KPAY`) and block `UNPAID` pickups.
   - Audit every scan in `TblQrCheckinLogs` (`ScannedBy`, `ScannedAt`, `ScanResult`).
5. **Admin Analytics Dashboard**
   - Today's & Monthly order summaries, External sales revenue (Cash vs. KPay), Skipped meal count, Average food rating, Daily order trend chart, Top-rated foods, User feedback list.

---

## Part B – User Portal & Smart Recommendation
1. **User Registration, Login & Profile**
   - External customer self-registration; Employee & Customer login/logout; role-based UI; view/update profile.
2. **Privacy-First Dietary, Wellness & Allergy Profile**
   - Optional `TblUserPreferences` for Allergies (Peanut, Seafood/Shrimp, Egg, Milk), Dietary (No Beef, No Pork, Vegetarian, Halal), Wellness (Low Sugar, Low Salt, Low Oil, Low Spice).
   - Hidden from Admin & Kitchen; includes medical disclaimer.
3. **Smart Rule-Based Food Recommendation & Alternatives**
   - Compare user preferences against food tags & allergens when viewing menus:
     - **Red**: Allergy warning (Priority 1)
     - **Yellow**: Dietary / Wellness caution (Priority 2)
     - **Green**: Recommended
   - Show warning reasons, suggest `SUBSTITUTE` dishes with one-click selection, and allow user override (`OverrideWarning`).
4. **Dual-Role Meal Pre-Order (Breakfast & Lunch)**
   - View published daily/upcoming menus; disable ordering when no menu is available or past `CutoffTime`.
   - **Employee**: Company-covered (`COMPANY_COVERED`), max 1 meal per meal type, order Main/Substitute or `SKIP`.
   - **External Customer**: View `ExternalPrice`, select quantity, pay on pickup (`UNPAID`), edit/cancel before `CutoffTime`.
5. **Secure QR Ticket, Order History & Feedback**
   - Generate QR from `QrToken` (no PII) + unique `OrderCode`.
   - View order history (`CONFIRMED`, `PICKED_UP`, `CANCELLED`, `SKIPPED`).
   - Submit 1–5 star rating and short comment (`TblMealFeedbacks`) for `PICKED_UP` orders.

---

## Database Schema (`SmartCompanyCanteenDB`)
10 tables: `TblUsers`, `TblPreferences`, `TblUserPreferences`, `TblFoods`, `TblFoodAllergens`, `TblDailyMenus`, `TblDailyMenuItems`, `TblOrders`, `TblQrCheckinLogs`, `TblMealFeedbacks`.
