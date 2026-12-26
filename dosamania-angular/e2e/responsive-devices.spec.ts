import { test, expect, Page } from '@playwright/test';

async function loginAsSuperAdmin(page: Page) {
  await page.goto('http://localhost:4200/login');
  await page.evaluate(() => localStorage.clear());
  await page.reload();
  await page.locator('#usernameInput').fill('Krips@Dosamania');
  await page.locator('#passwordInput').fill('9925133638');
  await page.locator('#loginSubmitBtn').click();
  await page.waitForURL('**/dashboard');
}

const ROUTES = ['/dashboard', '/tables', '/pos', '/billing', '/menu', '/summary', '/users'];

test.describe('Multi-Device Responsive Compatibility (Mobile, Tablet, Laptop)', () => {

  test('Mobile (412x915 & 360x800): no horizontal overflow, locked header/footer, tabbed POS', async ({ page }) => {
    for (const vp of [{ width: 412, height: 915 }, { width: 360, height: 800 }]) {
      await page.setViewportSize(vp);
      await loginAsSuperAdmin(page);

      for (const route of ROUTES) {
        await page.goto(`http://localhost:4200${route}`);
        await page.waitForLoadState('domcontentloaded');
        await page.waitForTimeout(250);

        const overflow = await page.evaluate(() => ({
          scrollWidth: document.documentElement.scrollWidth,
          innerWidth: window.innerWidth,
          scrollY: window.scrollY
        }));
        expect(overflow.scrollWidth).toBeLessThanOrEqual(overflow.innerWidth + 1);
        expect(overflow.scrollY).toBe(0);

        await expect(page.locator('#mobileHeader')).toBeVisible();
        await expect(page.locator('#mobileBottomNav')).toBeVisible();
      }

      // Verify mobile POS uses tabbed switcher
      await page.goto('http://localhost:4200/pos');
      await expect(page.locator('#mobileMenuTabBtn')).toBeVisible();
      await expect(page.locator('#mobileCartTabBtn')).toBeVisible();
    }
  });

  test('Tablet Portrait (768x1024) & Tablet Landscape (800x1280): drawer sidebar + side-by-side POS split', async ({ page }) => {
    for (const vp of [{ width: 768, height: 1024 }, { width: 800, height: 1280 }]) {
      await page.setViewportSize(vp);
      await loginAsSuperAdmin(page);

      // Sidebar should be collapsed off-canvas on tablet (< 1024px)
      const sidebarBox = await page.locator('aside').boundingBox();
      expect(sidebarBox!.x + sidebarBox!.width).toBeLessThanOrEqual(1);
      await expect(page.locator('#mobileHeader')).toBeVisible();
      await expect(page.locator('#mobileBottomNav')).toBeVisible();

      // POS should render BOTH Menu grid AND Order Cart side-by-side cleanly!
      await page.goto('http://localhost:4200/pos');
      await page.waitForLoadState('domcontentloaded');
      await page.waitForTimeout(300);

      await expect(page.locator('#mobileMenuTabBtn')).not.toBeVisible();
      const gridBox = await page.locator('#productGrid').boundingBox();
      const requestBillBox = await page.locator('#posRequestBillBtn').boundingBox();
      expect(gridBox).not.toBeNull();
      expect(requestBillBox).not.toBeNull();
      expect(gridBox!.width).toBeGreaterThanOrEqual(380);
      expect(requestBillBox!.x).toBeGreaterThan(gridBox!.x);

      // Check zero horizontal overflow across all routes
      for (const route of ROUTES) {
        await page.goto(`http://localhost:4200${route}`);
        await page.waitForLoadState('domcontentloaded');
        await page.waitForTimeout(200);
        const overflow = await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1);
        expect(overflow).toBeTruthy();
      }
    }
  });

  test('Laptop (1024x768, 1280x720, 1366x768): persistent sidebar, desktop header, visible POS controls', async ({ page }) => {
    for (const vp of [{ width: 1024, height: 768 }, { width: 1280, height: 720 }, { width: 1366, height: 768 }]) {
      await page.setViewportSize(vp);
      await loginAsSuperAdmin(page);

      // Persistent sidebar & desktop header visible
      await expect(page.locator('aside')).toBeVisible();
      const sidebarBox = await page.locator('aside').boundingBox();
      expect(sidebarBox!.x).toBe(0);
      await expect(page.locator('#desktopHeader')).toBeVisible();
      await expect(page.locator('#headerLogoutBtn')).toBeVisible();
      await expect(page.locator('#mobileBottomNav')).not.toBeVisible();

      // Check logout button does not overflow viewport right edge
      const logoutBox = await page.locator('#headerLogoutBtn').boundingBox();
      expect(logoutBox!.x + logoutBox!.width).toBeLessThanOrEqual(vp.width);

      // On POS, verify menu grid and Request Bill button both fit inside viewport vertically & horizontally
      await page.goto('http://localhost:4200/pos');
      await page.waitForLoadState('domcontentloaded');
      await page.waitForTimeout(300);

      await expect(page.locator('#productGrid')).toBeVisible();
      const reqBillBox = await page.locator('#posRequestBillBtn').boundingBox();
      expect(reqBillBox).not.toBeNull();
      expect(reqBillBox!.y + reqBillBox!.height).toBeLessThanOrEqual(vp.height);

      // Verify zero horizontal overflow across all routes
      for (const route of ROUTES) {
        await page.goto(`http://localhost:4200${route}`);
        await page.waitForLoadState('domcontentloaded');
        await page.waitForTimeout(200);
        const overflow = await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1);
        expect(overflow).toBeTruthy();
      }
    }
  });

});
