# Dosamania Restaurant Management System

Modern, high-performance restaurant POS, table management, cashier billing, and expense management system.

---

## 🏛️ Architecture

| Component | Framework / Tech | Port | Location |
|---|---|---|---|
| **Backend** | ASP.NET Core (.NET 10), Entity Framework Core, SQL Server / LocalDB | `http://localhost:5000` | [`DosamaniaApi/`](./DosamaniaApi) |
| **Frontend** | Angular 22 (Standalone Components, Signals), Tailwind CSS, Material Symbols | `http://localhost:4200` | [`dosamania-angular/`](./dosamania-angular) |
| **E2E Tests** | Playwright (Chromium Headless) | — | [`dosamania-angular/e2e/`](./dosamania-angular/e2e) |

---

## 🚀 Quick Start

### 1. Start the Backend API
Double-click `run-backend.bat` or run:
```bash
cd DosamaniaApi
dotnet run --urls "http://localhost:5000"
```

### 2. Start the Angular Frontend
Double-click `run-frontend.bat` or run:
```bash
cd dosamania-angular
npm start
```
Then open [http://localhost:4200](http://localhost:4200) in your browser.

---

## 🧪 Running Automated E2E Tests

```bash
cd dosamania-angular
npx playwright test
```

---

## ✨ Features

- **POS / Captain Terminal**: Fast dish search, category filter pills, real-time cart, dual Dine-In / Parcel ordering per table, cooking note instructions, and 1-click **Request Bill**.
- **Floor Management**: Unified dining hall view with live status tracking (`Free`, `Occupied`, `Billing`).
- **Billing & Cashier Desk**: Separate **Need to be Paid** (Unpaid) and **Paid Bills Ledger** tabs with itemized digital receipt inspection modals and instant settlement (`Cash`, `UPI`, `Card`).
- **Expenses Tracker**: Daily restaurant expense ledger with daily profit reconciliation.
- **Global Light / Dark UI**: Theme toggle with persistent preference saving.
