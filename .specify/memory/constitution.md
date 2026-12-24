# Smart Company Canteen — Project Constitution

## 1. Tech Stack & Solution Structure
- **Solution**: `Meals.slnx`
- **Backend**: `MealPlan.Api` (.NET Web API), `MealPlan.Domain` (Domain models, rules, enums)
- **Frontend**: `Meals.Web`
- **Database**: SQL Server (`SmartCompanyCanteenDB`, 10 `Tbl*` tables)

## 2. Core Principles
- **Privacy-First Dietary Data**: `TblUserPreferences` (allergies, dietary restrictions, wellness goals) must never be exposed to `ADMIN` or `KITCHEN` roles.
- **Strict RBAC**: Roles are `ADMIN`, `KITCHEN`, `EMPLOYEE`, `CUSTOMER` (`TblUsers.Role`). Enforce role checks on every endpoint and UI route.
- **Cutoff & Duplicate Guards**: Pre-orders, edits, and cancellations are blocked after `TblDailyMenus.CutoffTime`. Employees get at most 1 meal per `MenuDate` + `MealType` (or `SKIP`).
- **Secure QR Check-in**: `TblOrders.QrToken` uses a random GUID/token with zero PII. Unpaid (`UNPAID`) or `CANCELLED` orders cannot be picked up; duplicate scans are logged and blocked in `TblQrCheckinLogs`.
- **Simplicity (Ponytail)**: Prefer direct, minimal implementations over abstractions. No speculative features.
