import { test, expect } from '@playwright/test';

test.describe('Mobile Viewport (OnePlus 12R) Static Header & Footer', () => {
  test.use({
    viewport: { width: 412, height: 915 },
    hasTouch: true,
    isMobile: true
  });

  test('header and footer are static/fixed and never overwritten by menu or modals', async ({ page }) => {
    // 0. Log in as SuperAdmin to access /menu
    await page.goto('http://localhost:4200/login');
    await page.fill('#usernameInput', 'Krips@Dosamania');
    await page.fill('#passwordInput', '9925133638');
    await page.click('#loginSubmitBtn');
    await page.waitForURL('**/dashboard');

    await page.goto('http://localhost:4200/menu');
    await page.waitForLoadState('networkidle');

    const mobileHeader = page.locator('#mobileHeader');
    const mobileFooter = page.locator('#mobileBottomNav');

    // 1. Verify Header and Footer are visible
    await expect(mobileHeader).toBeVisible();
    await expect(mobileFooter).toBeVisible();

    // Verify Header contains Dosamania logo, theme toggle, and logout button
    await expect(mobileHeader.locator('span:has-text("Dosamania")')).toBeVisible();
    await expect(mobileHeader.locator('button[aria-label="Toggle dark/light mode"]')).toBeVisible();
    await expect(mobileHeader.locator('#mobileHeaderLogoutBtn')).toBeVisible();

    // Verify document root cannot scroll on mobile (header and footer never scroll)
    const rootScrollCheck = await page.evaluate(() => {
      window.scrollTo(0, 500);
      return {
        scrollY: window.scrollY,
        docHeight: document.documentElement.scrollHeight,
        innerHeight: window.innerHeight
      };
    });
    expect(rootScrollCheck.scrollY).toBe(0);
    expect(rootScrollCheck.docHeight).toBeLessThanOrEqual(rootScrollCheck.innerHeight);

    // Verify Footer contains all navigation options
    await expect(mobileFooter.locator('a[routerLink="/tables"]')).toBeVisible();
    await expect(mobileFooter.locator('a[routerLink="/pos"]')).toBeVisible();
    await expect(mobileFooter.locator('a[routerLink="/billing"]')).toBeVisible();
    await expect(mobileFooter.locator('a[routerLink="/dashboard"]')).toBeVisible();
    await expect(mobileFooter.locator('a[routerLink="/menu"]')).toBeVisible();

    // Verify initial bounding box
    const headerBoxBefore = await mobileHeader.boundingBox();
    const footerBoxBefore = await mobileFooter.boundingBox();
    expect(headerBoxBefore).not.toBeNull();
    expect(footerBoxBefore).not.toBeNull();
    expect(headerBoxBefore!.y).toBe(0);
    expect(Math.round(footerBoxBefore!.y + footerBoxBefore!.height)).toBe(915);

    // 2. Scroll the menu list and verify header/footer stay fixed (static)
    const menuContainer = page.locator('div.overflow-y-auto').first();
    await menuContainer.evaluate(el => el.scrollBy(0, 400));
    await page.waitForTimeout(300);

    const headerBoxAfterScroll = await mobileHeader.boundingBox();
    const footerBoxAfterScroll = await mobileFooter.boundingBox();
    expect(headerBoxAfterScroll!.y).toBe(0);
    expect(Math.round(footerBoxAfterScroll!.y + footerBoxAfterScroll!.height)).toBe(915);

    // 3. Open Add Dish Modal
    const addDishBtn = page.locator('#addNewDishBtn');
    await expect(addDishBtn).toBeVisible();
    await addDishBtn.click();

    const dishModal = page.locator('#dishModal');
    await expect(dishModal).toBeVisible();

    // Header and Footer MUST still be visible and not covered!
    await expect(mobileHeader).toBeVisible();
    await expect(mobileHeader.locator('span:has-text("Dosamania")')).toBeVisible();
    await expect(mobileFooter).toBeVisible();
    await expect(mobileFooter.locator('a[routerLink="/menu"]')).toBeVisible();

    // Verify modal bounding rect does NOT overlap Header or Footer
    const headerBox = (await mobileHeader.boundingBox())!;
    const footerBox = (await mobileFooter.boundingBox())!;
    const modalBox = (await dishModal.boundingBox())!;

    // Modal top should be below or at header bottom
    expect(modalBox.y).toBeGreaterThanOrEqual(headerBox.y + headerBox.height - 2);
    // Modal bottom should be above or at footer top
    expect(modalBox.y + modalBox.height).toBeLessThanOrEqual(footerBox.y + 2);

    // Close dish modal
    await page.locator('button:has-text("Cancel")').click();
    await expect(dishModal).not.toBeVisible();

    // 4. Open Category Modal
    const tabCategoriesBtn = page.locator('#tabCategoriesBtn');
    await tabCategoriesBtn.click();

    const addCategoryBtn = page.locator('#addNewCategoryBtn');
    await expect(addCategoryBtn).toBeVisible();
    await addCategoryBtn.click();

    const categoryModal = page.locator('#categoryNameInput');
    await expect(categoryModal).toBeVisible();

    // Header and Footer MUST still be visible
    await expect(mobileHeader).toBeVisible();
    await expect(mobileFooter).toBeVisible();

    const catModalContainer = page.locator('div.fixed.top-14.bottom-16 > div');
    const catModalBox = (await catModalContainer.boundingBox())!;
    expect(catModalBox.y).toBeGreaterThanOrEqual(headerBox.y + headerBox.height - 2);
    expect(catModalBox.y + catModalBox.height).toBeLessThanOrEqual(footerBox.y + 2);

    // 5. Verify on /pos that header, search bar, and footer stay fixed/non-scrollable and don't overlap table strip
    await page.goto('http://localhost:4200/pos');
    await page.waitForLoadState('networkidle');
    await page.locator('#mobileSearchToggleBtn').click();
    const posSearchInput = page.locator('#posMobileSearchInput');
    await expect(posSearchInput).toBeVisible();

    const expandedHeaderBox = (await mobileHeader.boundingBox())!;
    const tableStripBox = (await page.locator('#posTableSelectorStrip').boundingBox())!;
    expect(expandedHeaderBox.y).toBe(0);
    expect(tableStripBox.y).toBeGreaterThanOrEqual(expandedHeaderBox.y + expandedHeaderBox.height - 1);

    const posFooterBox = (await mobileFooter.boundingBox())!;
    expect(Math.round(posFooterBox.y + posFooterBox.height)).toBe(915);
  });
});
