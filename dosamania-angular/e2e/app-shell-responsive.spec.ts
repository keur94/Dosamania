import { test, expect, Page, Locator } from '@playwright/test';

const BASE_URL = process.env['APP_BASE_URL'] || 'http://localhost:4200';

function createValidJwt(): string {
  const header = Buffer.from(JSON.stringify({ alg: 'HS256', typ: 'JWT' })).toString('base64url');
  const exp = Math.floor(Date.now() / 1000) + 3600 * 12;
  const payload = Buffer.from(
    JSON.stringify({ sub: '1', name: 'Krips@Dosamania', role: 'SuperAdmin', exp })
  ).toString('base64url');
  return `${header}.${payload}.mocksignature`;
}

async function setupMockSession(page: Page) {
  const token = createValidJwt();
  const nowIso = new Date().toISOString();

  const twoHoursAgoIso = new Date(Date.now() - 144 * 60 * 1000).toISOString();

  await page.route('**/api/**', async route => {
    const url = route.request().url();
    if (url.includes('/api/tables')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([
          { id: 1, name: 'Table 01', status: 'Occupied', activeOrderId: 101, activeItemCount: 2, activeTotal: 580, startedAt: twoHoursAgoIso },
          { id: 2, name: 'Table 02', status: 'Free', activeOrderId: null, activeItemCount: 0, activeTotal: 0, startedAt: null }
        ])
      });
    }
    if (url.includes('/api/categories')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([{ id: 1, name: 'Dosa', sortOrder: 1, productCount: 2 }])
      });
    }
    if (url.includes('/api/products')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([
          { id: 1, name: 'Mysore Masala Dosa', price: 140, categoryId: 1, categoryName: 'Dosa', isActive: true },
          { id: 2, name: 'Paneer Cheese Dosa', price: 180, categoryId: 1, categoryName: 'Dosa', isActive: true }
        ])
      });
    }
    if (url.includes('/api/orders/table/')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          id: 101,
          diningTableId: 1,
          tableName: 'Table 1',
          status: 'Open',
          createdAt: nowIso,
          updatedAt: nowIso,
          subtotal: 320,
          items: [
            { id: 1, productId: 1, productName: 'Mysore Masala Dosa', categoryName: 'Dosa', quantity: 2, unitPrice: 140, lineTotal: 280, note: 'Extra crisp', isParcel: false }
          ]
        })
      });
    }
    if (url.includes('/api/orders')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([
          {
            id: 101,
            diningTableId: 1,
            tableName: 'Table 1',
            status: 'Open',
            createdAt: nowIso,
            updatedAt: nowIso,
            subtotal: 280,
            items: [
              { id: 1, productId: 1, productName: 'Mysore Masala Dosa', categoryName: 'Dosa', quantity: 2, unitPrice: 140, lineTotal: 280, note: 'Extra crisp', isParcel: false }
            ]
          }
        ])
      });
    }
    if (url.includes('/api/bills')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify([
          {
            id: 501,
            orderId: 100,
            diningTableId: 2,
            tableName: 'Table 2',
            subtotal: 240,
            tax: 0,
            totalAmount: 240,
            isPaid: false,
            paymentMethod: null,
            amountReceived: null,
            paidAt: null,
            createdAt: nowIso,
            items: []
          }
        ])
      });
    }
    if (url.includes('/api/summary/daily')) {
      return route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          date: nowIso.slice(0, 10),
          totalRevenue: 12450,
          totalExpenses: 1200,
          netProfit: 11250,
          totalOrders: 28,
          totalBills: 26,
          paidBills: 25,
          unpaidBills: 1,
          averageOrderValue: 445,
          topDishes: [],
          categoryBreakdown: [],
          hourlyOrders: []
        })
      });
    }
    return route.fulfill({ status: 200, contentType: 'application/json', body: '[]' });
  });

  await page.addInitScript(
    ({ authToken }) => {
      localStorage.setItem('dosamania_auth_token', authToken);
      localStorage.setItem(
        'dosamania_auth_user',
        JSON.stringify({ id: 1, username: 'Krips@Dosamania', role: 'SuperAdmin' })
      );
      localStorage.setItem('dosamania-theme', 'dark');
    },
    { authToken: token }
  );
}

async function expectTouchTargetAtLeast48(locator: Locator, label: string) {
  const box = await locator.boundingBox();
  expect(box, `${label} boundingBox should exist`).not.toBeNull();
  expect(box!.width, `${label} width >= 48`).toBeGreaterThanOrEqual(47.5);
  expect(box!.height, `${label} height >= 48`).toBeGreaterThanOrEqual(47.5);
}

test.describe('Responsive Restaurant App Shell', () => {
  test('Mobile (<768px): fixed bottom nav (POS, Tables, Billing, Admin) >=48px, KDS hidden, theme toggle, tabular-nums', async ({ page }) => {
    await setupMockSession(page);
    await page.setViewportSize({ width: 375, height: 812 });
    await page.goto(`${BASE_URL}/pos`);
    await page.waitForSelector('#mobileBottomNav');

    const header = page.locator('#mobileHeader');
    const bottomNav = page.locator('#mobileBottomNav');
    await expect(header).toBeVisible();
    await expect(bottomNav).toBeVisible();

    // Compact header shows brand & page without branch/shift button
    await expect(header.locator('span:has-text("Dosamania")')).toBeVisible();
    await expect(page.locator('#mobileBranchShiftBtn')).toHaveCount(0);

    // All mobile header buttons >= 48x48
    await expectTouchTargetAtLeast48(page.locator('#mobileSearchToggleBtn'), 'Mobile search toggle');
    await expectTouchTargetAtLeast48(header.locator('button[aria-label="Toggle dark/light mode"]'), 'Mobile theme toggle');
    await expectTouchTargetAtLeast48(page.locator('#mobileHeaderLogoutBtn'), 'Mobile logout');

    // Bottom nav has POS, Tables, Billing, Admin (KDS hidden) and all >= 48x48
    const posTab = bottomNav.locator('a[routerLink="/pos"]');
    const tablesTab = bottomNav.locator('a[routerLink="/tables"]');
    const billingTab = bottomNav.locator('a[routerLink="/billing"]');
    const adminTab = page.locator('#mobileAdminNavBtn');

    await expect(bottomNav.locator('a[routerLink="/kds"]')).toHaveCount(0);
    await expect(posTab).toContainText('POS');
    await expect(tablesTab).toContainText('Tables');
    await expect(billingTab).toContainText('Billing');
    await expect(adminTab).toContainText('Admin');

    await expectTouchTargetAtLeast48(posTab, 'Mobile POS tab');
    await expectTouchTargetAtLeast48(tablesTab, 'Mobile Tables tab');
    await expectTouchTargetAtLeast48(billingTab, 'Mobile Billing tab');
    await expectTouchTargetAtLeast48(adminTab, 'Mobile Admin tab');

    // Verify bottom nav is anchored to bottom and no horizontal overflow
    const navBox = (await bottomNav.boundingBox())!;
    expect(Math.round(navBox.y + navBox.height)).toBe(812);
    const overflow = await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1);
    expect(overflow).toBeTruthy();

    // Verify tabular-nums on badges
    const badgeVariant = await posTab.locator('[role="status"]').evaluate(el => getComputedStyle(el).fontVariantNumeric);
    expect(badgeVariant).toContain('tabular-nums');

    // Toggle theme light <-> dark
    await header.locator('button[aria-label="Toggle dark/light mode"]').click();
    await expect(page.locator('html')).not.toHaveClass(/dark/);
    await expect(page.locator('meta[name="color-scheme"]')).toHaveAttribute('content', 'light');
    await header.locator('button[aria-label="Toggle dark/light mode"]').click();
    await expect(page.locator('html')).toHaveClass(/dark/);
    await expect(page.locator('meta[name="color-scheme"]')).toHaveAttribute('content', 'dark');

    // Open Admin sheet and navigate to Billing
    await adminTab.click();
    await expect(page.locator('#mobileAdminSheet')).toBeVisible();
    await page.keyboard.press('Escape');
    await expect(page.locator('#mobileAdminSheet')).not.toBeVisible();

    await billingTab.click();
    await expect(page).toHaveURL(/\/billing/);

    // Verify Table card timer ("2h 24m") stays on one line and bottom BILLED value is not clipped
    await tablesTab.click();
    await expect(page).toHaveURL(/\/tables/);
    const card1 = page.locator('#tableCard_1');
    const timer1 = page.locator('#tableCardTimer_1');
    const billed1 = page.locator('#tableBilledValue_1');
    await expect(card1).toBeVisible();
    await expect(timer1).toContainText('2h 24m');
    const cardBox = (await card1.boundingBox())!;
    const timerBox = (await timer1.boundingBox())!;
    const billedBox = (await billed1.boundingBox())!;
    expect(Math.abs(cardBox.width - cardBox.height)).toBeLessThanOrEqual(4);
    expect(timerBox.height).toBeLessThanOrEqual(20);
    expect(billedBox.y + billedBox.height).toBeLessThanOrEqual(cardBox.y + cardBox.height);
  });

  test('Tablet (768px-1024px): 64px collapsible left icon rail in portrait and landscape', async ({ page }) => {
    await setupMockSession(page);

    for (const vp of [{ width: 768, height: 1024 }, { width: 960, height: 640 }]) {
      await page.setViewportSize(vp);
      await page.goto(`${BASE_URL}/pos`);
      await page.waitForSelector('#appSidebar');

      // Mobile bottom nav hidden on tablet
      await expect(page.locator('#mobileBottomNav')).not.toBeVisible();

      const sidebar = page.locator('#appSidebar');
      await expect(sidebar).toBeVisible();
      const railBox = (await sidebar.boundingBox())!;
      expect(Math.round(railBox.width)).toBe(64);
      expect(railBox.x).toBe(0);

      // Every rail link & button >= 48x48 (Billing replaces KDS)
      await expect(sidebar.locator('a[routerLink="/kds"]')).toHaveCount(0);
      await expectTouchTargetAtLeast48(page.locator('#tabletRailExpandBtn'), 'Tablet rail expand btn');
      await expectTouchTargetAtLeast48(sidebar.locator('a[routerLink="/pos"]'), 'Tablet rail POS');
      await expectTouchTargetAtLeast48(sidebar.locator('a[routerLink="/tables"]'), 'Tablet rail Tables');
      await expectTouchTargetAtLeast48(sidebar.locator('a[routerLink="/billing"]'), 'Tablet rail Billing');
      await expectTouchTargetAtLeast48(page.locator('#sidebarLogoutBtn'), 'Tablet rail Logout');

      // Expand rail to full labels, then collapse back to 64px rail
      await page.locator('#tabletRailExpandBtn').click();
      await expect.poll(async () => Math.round((await sidebar.boundingBox())!.width)).toBe(260);
      await page.locator('#tabletRailCollapseBtn').click();
      await expect.poll(async () => Math.round((await sidebar.boundingBox())!.width)).toBe(64);

      // Collapse rail completely via header toggle, then restore
      await page.locator('#tabletHeaderRailToggleBtn').click();
      await expect.poll(async () => Math.round((await sidebar.boundingBox())!.width)).toBe(0);
      await page.locator('#tabletHeaderRailToggleBtn').click();
      await expect.poll(async () => Math.round((await sidebar.boundingBox())!.width)).toBe(64);

      const overflow = await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1);
      expect(overflow).toBeTruthy();
    }
  });

  test('Laptop (1024px+): persistent sidebar with labels & shortcut hints, top quick-search bar, >=48px targets', async ({ page }) => {
    await setupMockSession(page);
    await page.setViewportSize({ width: 1280, height: 800 });
    await page.goto(`${BASE_URL}/dashboard`);
    await page.waitForSelector('#appSidebar');

    const sidebar = page.locator('#appSidebar');
    const desktopHeader = page.locator('#desktopHeader');
    await expect(sidebar).toBeVisible();
    await expect(desktopHeader).toBeVisible();
    await expect(page.locator('#mobileBottomNav')).not.toBeVisible();

    const sidebarBox = (await sidebar.boundingBox())!;
    expect(sidebarBox.width).toBeGreaterThanOrEqual(256);

    // Check icon + label + keyboard shortcut hints (KDS hidden, Billing & Cashier at Alt+3)
    await expect(sidebar.locator('a[routerLink="/kds"]')).toHaveCount(0);
    const billingLink = sidebar.locator('a[routerLink="/billing"]');
    await expect(billingLink).toContainText('Billing & Cashier');
    await expect(billingLink.locator('kbd')).toContainText('Alt+3');
    await expectTouchTargetAtLeast48(billingLink, 'Desktop Billing link');
    await expectTouchTargetAtLeast48(page.locator('#themeToggleBtn'), 'Desktop theme toggle');
    await expectTouchTargetAtLeast48(page.locator('#headerLogoutBtn'), 'Desktop logout');
    await expect(page.locator('#desktopBranchShiftBtn')).toHaveCount(0);

    // Verify tabular-nums on shortcut kbd & badges
    const kbdTabular = await billingLink.locator('kbd').evaluate(el => getComputedStyle(el).fontVariantNumeric);
    expect(kbdTabular).toContain('tabular-nums');

    // Keyboard shortcut Alt+3 navigates to Billing
    await page.keyboard.press('Alt+3');
    await expect(page).toHaveURL(/\/billing/);

    // Ctrl+K focuses quick-search bar and navigates via Enter
    await page.keyboard.press('Control+k');
    const searchInput = page.locator('#posSearchInput');
    await expect(searchInput).toBeFocused();
    await searchInput.fill('Tables');
    await expect(page.locator('#quickSearchListbox')).toBeVisible();
    await page.keyboard.press('Enter');
    await expect(page).toHaveURL(/\/pos|\/tables/);

    // Theme toggle works cleanly
    await page.locator('#themeToggleBtn').click();
    await expect(page.locator('html')).not.toHaveClass(/dark/);
    await expect(page.locator('#themeToggleBtn')).toContainText('Light');
    await page.locator('#themeToggleBtn').click();
    await expect(page.locator('html')).toHaveClass(/dark/);
    await expect(page.locator('#themeToggleBtn')).toContainText('Dark');
  });
});
