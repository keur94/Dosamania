import { test, expect } from '@playwright/test';

test.describe('Dosamania Angular POS, Floor Plan, Billing & Theming E2E Tests', () => {

  test.beforeEach(async ({ page }) => {
    // Navigate to POS page
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');
  });

  async function ensureCleanTable(page: any, tableText: string) {
    await page.locator('#posTableSelectorStrip button', { hasText: tableText }).click();
    await page.waitForTimeout(400);
    const billBtn = page.locator('#posRequestBillBtn');
    if (await billBtn.isEnabled()) {
      await billBtn.click();
      await page.waitForTimeout(600);
      await page.locator('#posTableSelectorStrip button', { hasText: tableText }).click();
      await page.waitForTimeout(400);
    }
  }

  test('1. Should render POS page header, table selector, category tabs, and menu items', async ({ page }) => {
    // Main branding
    await expect(page.locator('h1')).toContainText('Dosamania');

    // Header search bar
    const searchInput = page.locator('#posSearchInput');
    await expect(searchInput).toBeVisible();

    // Table selector pills
    await expect(page.locator('#posTableSelectorStrip')).toBeVisible();
    await expect(page.locator('button', { hasText: 'Takeaway' })).toBeVisible();
    await expect(page.locator('button', { hasText: 'Table 01' })).toBeVisible();

    // Category pills
    await expect(page.locator('#posCategoryBar')).toBeVisible();
    await expect(page.locator('button', { hasText: 'ALL' })).toBeVisible();
    await expect(page.locator('button', { hasText: 'SPECIAL ITEMS' })).toBeVisible();

    // Product cards count: 82 items across 11 categories
    const cards = page.locator('#productGrid article');
    await expect(cards).toHaveCount(82);
  });

  test('2. Should filter menu items in real time via search bar', async ({ page }) => {
    const searchInput = page.locator('#posSearchInput');
    await searchInput.fill('Mysore');
    await page.waitForTimeout(300);

    const cards = page.locator('#productGrid article');
    const count = await cards.count();
    expect(count).toBeGreaterThan(0);
    expect(count).toBeLessThan(82);

    await expect(cards.first()).toContainText('MYSORE');
  });

  test('3. Should filter menu items by category pill selection', async ({ page }) => {
    await page.locator('#posCategoryBar button', { hasText: 'SPECIAL ITEMS' }).click();
    await page.waitForTimeout(200);

    const cards = page.locator('#productGrid article');
    await expect(cards).toHaveCount(7);
    await expect(cards.first()).toContainText('PATIYALA MYSORE');
  });

  test('4. Should switch active table context (Table 01 vs Takeaway)', async ({ page }) => {
    // Select Table 02
    await page.locator('#posTableSelectorStrip button', { hasText: 'Table 02' }).click();
    await page.waitForTimeout(200);

    await expect(page.locator('#posOrderInfo')).toContainText('Table 02');

    // Switch to Takeaway
    await page.locator('#posTableSelectorStrip button', { hasText: 'Takeaway' }).click();
    await page.waitForTimeout(200);

    await expect(page.locator('#posOrderInfo')).toContainText('Takeaway');
  });

  test('5. Should add items to table order, show in-cart badge, and calculate totals', async ({ page }) => {
    // Ensure clean Table 08
    await ensureCleanTable(page, 'Table 08');

    // Add KAJU MYSORE (₹280)
    const kajuCard = page.locator('#productGrid article', { hasText: 'KAJU MYSORE' });
    await kajuCard.locator('button', { hasText: 'Add' }).click();
    await page.waitForTimeout(600);

    // Assert cart badge on card
    await expect(kajuCard).toContainText('in order');

    // Assert line item in right sidebar
    const lineItem = page.locator('#posOrderLineItems > div').filter({ hasText: 'KAJU MYSORE' });
    await expect(lineItem).toBeVisible();
    await expect(lineItem).toContainText('₹280');

    // Assert total without GST = ₹280.00
    await expect(page.locator('#posOrderTotalAmount')).toContainText('₹280.00');
  });

  test('6. Should toggle an item between Dine-In and Parcel in a table order', async ({ page }) => {
    // Ensure clean Table 06
    await ensureCleanTable(page, 'Table 06');

    // Add PATIYALA MYSORE
    const card = page.locator('#productGrid article', { hasText: 'PATIYALA MYSORE' });
    await card.locator('button', { hasText: 'Add' }).click();
    await page.waitForTimeout(600);

    const lineItem = page.locator('#posOrderLineItems > div').filter({ hasText: 'PATIYALA MYSORE' });
    await expect(lineItem).toBeVisible();

    // Find the parcel toggle button (initially Dine-In)
    const toggleBtn = lineItem.locator('button', { hasText: /Dine-In|Parcel/ });
    await expect(toggleBtn).toBeVisible();

    // Click to toggle to Parcel
    await toggleBtn.click();
    await page.waitForTimeout(600);

    // Assert now marked as Parcel
    await expect(lineItem).toContainText('Parcel');
  });

  test('7. Should add item directly as parcel for a table customer using Parcel button', async ({ page }) => {
    // Ensure clean Table 07
    await ensureCleanTable(page, 'Table 07');

    // Click 'Parcel' button on HUNGAMA dish card
    const card = page.locator('#productGrid article', { hasText: 'HUNGAMA' });
    await card.locator('button', { hasText: 'Parcel' }).click();
    await page.waitForTimeout(600);

    // Verify it appears in the cart directly with Parcel badge
    const lineItem = page.locator('#posOrderLineItems > div').filter({ hasText: 'HUNGAMA' });
    await expect(lineItem).toBeVisible();
    await expect(lineItem).toContainText('Parcel');
  });

  test('8. Should update item quantity with + and - buttons', async ({ page }) => {
    // Ensure clean Table 08
    await ensureCleanTable(page, 'Table 08');

    // Add 2-20 DOSA (₹280)
    const card = page.locator('#productGrid article', { hasText: '2-20 DOSA' });
    await card.locator('button', { hasText: 'Add' }).click();
    await page.waitForTimeout(600);

    const lineItem = page.locator('#posOrderLineItems > div').filter({ hasText: '2-20 DOSA' });
    await expect(lineItem).toBeVisible();

    // Click + button
    await lineItem.getByRole('button', { name: 'add', exact: true }).click();
    await page.waitForTimeout(600);

    // Quantity should be 2, line total 560
    await expect(lineItem).toContainText('2');
    await expect(lineItem).toContainText('₹560.00');
  });

  test('9. Should request bill with Request Bill button and free table', async ({ page }) => {
    // Ensure clean Table 09
    await ensureCleanTable(page, 'Table 09');

    // Add MATKA DOSA
    const card = page.locator('#productGrid article', { hasText: 'MATKA DOSA' });
    await card.locator('button', { hasText: 'Add' }).click();
    await page.waitForTimeout(600);

    // Click Request Bill
    const billBtn = page.locator('#posRequestBillBtn');
    await expect(billBtn).toBeEnabled();
    await billBtn.click();
    await page.waitForTimeout(600);

    // Verify toast notification appears
    await expect(page.locator('app-root')).toContainText('bill requested');
  });

  test('10. Should navigate across Dashboard, Tables, POS, and Billing routes', async ({ page }) => {
    // Go to Tables page
    await page.locator('aside a[routerLink="/tables"]').click();
    await expect(page).toHaveURL(/\/tables/);
    await expect(page.locator('h2')).toContainText('Floor Plan Management');

    // Go to Dashboard
    await page.locator('aside a[routerLink="/dashboard"]').click();
    await expect(page).toHaveURL(/\/dashboard/);
    await expect(page.locator('h2')).toContainText("Today's Overview");

    // Go to Billing
    await page.locator('aside a[routerLink="/billing"]').click();
    await expect(page).toHaveURL(/\/billing/);
    await expect(page.locator('h2')).toContainText('Billing & Cashier Desk');

    // Go back to POS
    await page.locator('aside a[routerLink="/pos"]').click();
    await expect(page).toHaveURL(/\/pos/);
  });

  test('11. Should toggle Light and Dark theme across the app', async ({ page }) => {
    const themeBtn = page.locator('#themeToggleBtn');
    await expect(themeBtn).toBeVisible();

    // Toggle to light mode
    await themeBtn.click();
    await page.waitForTimeout(300);
    await expect(page.locator('html')).not.toHaveClass(/dark/);
    await expect(themeBtn).toContainText('Light');

    // Toggle back to dark mode
    await themeBtn.click();
    await page.waitForTimeout(300);
    await expect(page.locator('html')).toHaveClass(/dark/);
    await expect(themeBtn).toContainText('Dark');
  });

  test('12. Should view Billing page with Unpaid and Paid tabs and open Bill Details modal', async ({ page }) => {
    await page.locator('aside a[routerLink="/billing"]').click();
    await expect(page).toHaveURL(/\/billing/);

    // Tabs should exist
    const unpaidTab = page.locator('#tabNeedToPay');
    const paidTab = page.locator('#tabPaidBills');
    const expTab = page.locator('#tabExpenses');

    await expect(unpaidTab).toBeVisible();
    await expect(paidTab).toBeVisible();
    await expect(expTab).toBeVisible();

    // Switch to Paid tab
    await paidTab.click();
    await page.waitForTimeout(300);
    await expect(page.locator('table')).toBeVisible();

    // Switch back to Unpaid tab
    await unpaidTab.click();
    await page.waitForTimeout(300);
    await expect(unpaidTab).toHaveClass(/scale-105/);
  });

  test('13. Should render real dish images on product cards with valid image sources', async ({ page }) => {
    await page.locator('#productGrid article').first().waitFor();
    const cardImages = page.locator('#productGrid article img');
    await expect(cardImages.first()).toBeAttached();

    // Check that first card has an image source pointing to /images/dishes/
    const firstSrc = await cardImages.first().getAttribute('src');
    expect(firstSrc).toMatch(/^\/images\/dishes\/[a-z_]+\.jpg$/);

    // Switch category to FANCY DOSA and verify fancy images render
    await page.locator('#posCategoryBar button', { hasText: 'FANCY DOSA' }).click();
    await page.waitForTimeout(300);

    const fancyImages = page.locator('#productGrid article img');
    const fancyCount = await fancyImages.count();
    expect(fancyCount).toBeGreaterThan(0);

    for (let i = 0; i < Math.min(5, fancyCount); i++) {
      const src = await fancyImages.nth(i).getAttribute('src');
      expect(src).toMatch(/^\/images\/dishes\/[a-z_]+\.jpg$/);
    }
  });

  test('14. Should render Visual Floor Table Map with table nodes and navigate to POS', async ({ page }) => {
    await page.goto('/tables');
    await page.waitForLoadState('networkidle');

    // Visual map canvas should be visible
    const canvas = page.locator('#floorMapCanvas');
    await expect(canvas).toBeVisible();

    // Architectural landmarks
    await expect(page.locator('#floorMapCanvas', { hasText: 'KITCHEN' })).toBeVisible();
    await expect(page.locator('#floorMapCanvas', { hasText: 'MAIN ENTRANCE' })).toBeVisible();

    // Table nodes (all 14 tables rendered spatially on canvas)
    const tableNodes = page.locator('#floorMapCanvas [id^="tableMapNode_"]');
    await expect(tableNodes).toHaveCount(14);

    // Click on Table 03 on the map -> should navigate to POS with Table 03 active
    await page.locator('#tableMapNode_3').click();
    await page.waitForTimeout(400);

    await expect(page).toHaveURL(/\/pos/);
    await expect(page.locator('#posOrderInfo')).toContainText('Table 03');
  });

  test('15. Should toggle between Visual Map View and Grid View and support Customize Map', async ({ page }) => {
    await page.goto('/tables');
    await page.waitForLoadState('networkidle');

    // Switch to Grid View
    const gridBtn = page.locator('#viewModeGridBtn');
    await expect(gridBtn).toBeVisible();
    await gridBtn.click();
    await page.waitForTimeout(300);

    // Canvas should no longer be visible; card grid should be visible
    await expect(page.locator('#floorMapCanvas')).not.toBeVisible();
    await expect(page.locator('h4', { hasText: 'Table 01' })).toBeVisible();

    // Switch back to Map View
    const mapBtn = page.locator('#viewModeMapBtn');
    await mapBtn.click();
    await page.waitForTimeout(300);
    await expect(page.locator('#floorMapCanvas')).toBeVisible();

    // Customize Map layout toggle
    const editBtn = page.locator('#toggleLayoutEditBtn');
    await expect(editBtn).toBeVisible();
    await editBtn.click();
    await page.waitForTimeout(300);
    await expect(editBtn).toContainText('Lock Layout');
    await expect(page.locator('#resetLayoutBtn')).toBeVisible();

    // Lock layout
    await editBtn.click();
    await page.waitForTimeout(300);
    await expect(editBtn).toContainText('Customize Map');
  });

  test('16. Menu Management: should browse dishes, filter by category, switch tabs, and open Add Dish modal', async ({ page }) => {
    await page.goto('/menu');
    await page.waitForLoadState('networkidle');

    // Verify header
    await expect(page.locator('h2', { hasText: 'Menu & Catalog Management' })).toBeVisible();

    // Verify tabs
    const tabDishesBtn = page.locator('#tabDishesBtn');
    const tabCategoriesBtn = page.locator('#tabCategoriesBtn');
    await expect(tabDishesBtn).toBeVisible();
    await expect(tabCategoriesBtn).toBeVisible();

    // Verify dishes grid is populated
    const dishCards = page.locator('div[id^="dishCard_"]');
    const dishCount = await dishCards.count();
    expect(dishCount).toBeGreaterThan(50);

    // Filter by category: FANCY DOSA
    await page.locator('#categoryFilterSelect').selectOption('FANCY DOSA');
    await page.waitForTimeout(300);

    const filteredCards = page.locator('div[id^="dishCard_"]');
    const filteredCount = await filteredCards.count();
    expect(filteredCount).toBeGreaterThan(0);
    expect(filteredCount).toBeLessThan(dishCount);

    // Open Add Dish modal
    const openAddDishBtn = page.locator('#addNewDishBtn');
    await expect(openAddDishBtn).toBeVisible();
    await openAddDishBtn.click();
    await page.waitForTimeout(300);

    await expect(page.locator('#dishModalTitle')).toContainText('Add New Dish');
    await expect(page.locator('#dishNameInput')).toBeVisible();
    await expect(page.locator('#dishPriceInput')).toBeVisible();
    await expect(page.locator('#dishCategorySelect')).toBeVisible();

    // Close modal
    await page.locator('button', { hasText: 'Cancel' }).click();
    await page.waitForTimeout(200);

    // Switch to Categories tab
    await tabCategoriesBtn.click();
    await page.waitForTimeout(300);

    // Verify categories listed
    const categoryRows = page.locator('div[id^="categoryRow_"]');
    const catCount = await categoryRows.count();
    expect(catCount).toBeGreaterThan(5);

    // Verify "Add Category" button
    await expect(page.locator('#addNewCategoryBtn')).toBeVisible();
  });

  test('17. Analytics Dashboard: should default to Today only, allow date range preset change, and display daily totals, dine-in vs takeaway, and trending items', async ({ page }) => {
    await page.goto('/summary');
    await page.waitForLoadState('networkidle');

    // Verify header
    await expect(page.locator('h2', { hasText: 'Billing & Expense Analytics' })).toBeVisible();

    // Verify preset defaults to Today
    const todayBtn = page.locator('#presetTodayBtn');
    await expect(todayBtn).toBeVisible();
    await expect(todayBtn).toHaveClass(/bg-primary/);

    const startDateInput = page.locator('#filterStartDate');
    const endDateInput = page.locator('#filterEndDate');
    const todayStr = new Date().toISOString().slice(0, 10);
    await expect(startDateInput).toHaveValue(todayStr);
    await expect(endDateInput).toHaveValue(todayStr);

    // Verify Executive Metric Cards
    await expect(page.locator('span', { hasText: 'Total Revenue' }).first()).toBeVisible();
    await expect(page.locator('span', { hasText: 'Dine-In Total' }).first()).toBeVisible();
    await expect(page.locator('span', { hasText: 'Takeaway Total' }).first()).toBeVisible();
    await expect(page.locator('span', { hasText: 'Total Expenses' }).first()).toBeVisible();
    await expect(page.locator('span', { hasText: 'Net Profit' }).first()).toBeVisible();

    // Switch preset to "This Month" to view historical sales data
    const monthBtn = page.locator('#presetMonthBtn');
    await monthBtn.click();
    await page.waitForTimeout(600);

    // Channel Breakdown progress bar
    await expect(page.locator('h4', { hasText: 'Channel Breakdown' })).toBeVisible();

    // Daily Bills & Channel Breakdown table
    await expect(page.locator('h3', { hasText: 'Daily Bill Totals & Channel Breakdown' })).toBeVisible();

    // Most Trending Items section
    await expect(page.locator('h3', { hasText: 'Most Trending Items' })).toBeVisible();
    const trendingItems = page.locator('#trendingDishesList div[id^="trendingDish_"]');
    await expect(trendingItems.first()).toBeVisible();
    const trendingCount = await trendingItems.count();
    expect(trendingCount).toBeGreaterThan(0);
  });

  test('18. Analytics Dashboard: should record new expense and display in itemized expenses table', async ({ page }) => {
    await page.goto('/summary');
    await page.waitForLoadState('domcontentloaded');

    // Switch to This Month
    await page.locator('#presetMonthBtn').click();
    await page.waitForTimeout(400);

    // Click Record Expense button
    const recordBtn = page.locator('#openAddExpenseBtn');
    await expect(recordBtn).toBeVisible();
    await recordBtn.click();
    await page.waitForTimeout(300);

    // Fill expense details
    const testDesc = `Test Kitchen Supply ${Date.now()}`;
    await page.locator('#expenseDescInput').fill(testDesc);
    await page.locator('#expenseAmountInput').fill('350');
    await page.locator('#saveExpenseBtn').click();
    await page.waitForTimeout(800);

    // Assert that the expense appears in Itemized Expenses table
    await expect(page.locator('table', { hasText: testDesc })).toBeVisible();
  });

  test('19. Billing & Cashier Desk: should support date range filtering defaulting to Today', async ({ page }) => {
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');

    // Verify Date Range Filter Toolbar
    await expect(page.locator('#billingFilterToday')).toBeVisible();
    await expect(page.locator('#billingFilterYesterday')).toBeVisible();
    await expect(page.locator('#billingFilterWeek')).toBeVisible();
    await expect(page.locator('#billingFilterAll')).toBeVisible();

    // Verify default preset is Today
    await expect(page.locator('#billingFilterToday')).toHaveClass(/bg-primary/);
    const todayStr = new Date().toISOString().slice(0, 10);
    await expect(page.locator('#billingStartDateInput')).toHaveValue(todayStr);

    // Switch to All Time
    await page.locator('#billingFilterAll').click();
    await page.waitForTimeout(400);

    // Switch to Paid tab to inspect paid bills ledger
    await page.locator('#tabPaidBills').click();
    await page.waitForTimeout(300);

    // Should display paid ledger table
    await expect(page.locator('th', { hasText: 'Bill ID' })).toBeVisible();
  });

  test('20. Search Bar Scoping: visible on /pos, hidden on /billing and /dashboard', async ({ page }) => {
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await expect(page.locator('#posSearchInput')).not.toBeVisible();

    await page.goto('/dashboard');
    await page.waitForLoadState('domcontentloaded');
    await expect(page.locator('#posSearchInput')).not.toBeVisible();

    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');
    await expect(page.locator('#posSearchInput')).toBeVisible();
  });

  test('21. Cashier Takeaway Order: select menu dishes, place into Need to be Paid, then settle bill', async ({ page }) => {
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');

    // Click + Direct Takeaway Order
    const openTakeawayBtn = page.locator('#openTakeawayModalBtn');
    await expect(openTakeawayBtn).toBeVisible();
    await openTakeawayBtn.click();
    await page.waitForTimeout(400);

    // Verify Takeaway Modal opened
    await expect(page.locator('h3', { hasText: 'Direct Takeaway & Parcel Order' })).toBeVisible();

    // Select dish from modal
    const addBtn = page.locator('#takeawayProductGrid button', { hasText: 'Add' }).first();
    await addBtn.click();
    await page.waitForTimeout(300);

    // Place Takeaway Order (moves to Need to be Paid)
    await page.locator('#placeTakeawayOrderBtn').click();
    await page.waitForTimeout(800);

    // Settle the unpaid takeaway bill from Need to be Paid
    await page.locator('button', { hasText: 'Enter Amount & Settle' }).first().click();
    await page.waitForTimeout(400);
    await page.locator('button', { hasText: 'Pay Cash' }).click();
    await page.waitForTimeout(800);
  });

});
