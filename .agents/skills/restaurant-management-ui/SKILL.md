---
name: restaurant-management-ui
description: Design and build UI for restaurant management systems, including POS ordering, interactive floor/table maps, kitchen display systems (KDS), and inventory/analytics dashboards.
---

# Restaurant Management UI Guidelines

## 1. Ergonomics & Touch Targets (POS & Tablet Screens)
- **Minimum touch target:** Make all primary order buttons, modifiers, and table nodes at least `48px × 48px` with `8px` spacing to prevent mis-taps during rush hours.
- **Thumb-zone actions:** Keep primary checkout, send-to-kitchen, and split-bill actions anchored at the bottom or right edge of the screen.
- **Zero-scroll ordering:** Keep category tabs, menu grid, and active ticket summary visible simultaneously on tablet/desktop viewports (`1024px+`).

## 2. Semantic Color & Status System
- **Table & Order States:** Use consistent, high-contrast color badges paired with text/icons (never color alone):
  - **Available:** Neutral / Emerald (`#10B981`)
  - **Occupied / Ordering:** Amber (`#F59E0B`)
  - **Food Delayed / SLA Breached:** Crimson (`#EF4444`)
  - **Needs Cleaning / Bussing:** Slate / Blue (`#3B82F6`)
- **Dark Mode Support:** Provide a high-contrast dark theme (`#0F172A` surface, `#F8FAFC` text) for dim dining rooms and low-glare kitchen monitors.

## 3. Core Module Patterns
- **POS Order Screen:** Split-pane layout (65% searchable menu grid with dietary/spice badges + fast modifier drawer; 35% sticky order cart with item notes, tax/discount breakdown, and 1-tap KOT print/send).
- **Table & Floor Management:** Interactive grid or drag-and-drop floor plan showing table number, seat capacity, elapsed dining timer, server initials, and running bill total.
- **Kitchen Display System (KDS):** Multi-column ticket cards sorted by wait time with live elapsed timers, color-coded urgency headers, modifier highlights in bold, and 1-tap "Bump / Ready" actions.
- **Admin & Inventory Dashboard:** KPI summary cards (Daily Revenue, Avg Table Turnover, Active Covers, Low-Stock Alerts) above filterable data tables.

## 4. Typography & Data Clarity
- Use `tabular-nums` (`font-variant-numeric: tabular-nums`) on all prices, quantities, table numbers, and countdown timers so digits never jitter as values update.
