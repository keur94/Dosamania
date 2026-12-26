import { test, expect } from '@playwright/test';

test.describe('Occupied Table Dark Card, Light Font, Billed Value & Plaintext Password', () => {

  test('Plaintext password storage & login works, and occupied table shows dark bg, light font, and billed value', async ({ page, request }) => {
    // 1. Verify SuperAdmin login and plaintext password returned in /api/users
    const loginRes = await request.post('http://localhost:5000/api/auth/login', {
      data: { username: 'Krips@Dosamania', password: '9925133638' }
    });
    expect(loginRes.ok()).toBeTruthy();
    const { token } = await loginRes.json();

    const usersRes = await request.get('http://localhost:5000/api/users', {
      headers: { Authorization: `Bearer ${token}` }
    });
    expect(usersRes.ok()).toBeTruthy();
    const users = await usersRes.json();
    const superAdmin = users.find((u: any) => u.username === 'Krips@Dosamania');
    expect(superAdmin).toBeTruthy();
    expect(superAdmin.password).toBe('9925133638');

    // 2. Log in via UI
    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());
    await page.reload();

    await page.locator('#usernameInput').fill('Krips@Dosamania');
    await page.locator('#passwordInput').fill('9925133638');
    await page.locator('#loginSubmitBtn').click();
    await page.waitForURL('**/dashboard');

    // 3. Open POS and add an item to Table 06
    await page.goto('http://localhost:4200/pos');
    await page.waitForLoadState('domcontentloaded');

    const table6Btn = page.getByRole('button', { name: 'Table 06', exact: true });
    await expect(table6Btn).toBeVisible();
    await table6Btn.click();
    await page.waitForTimeout(400);

    // Clear Table 06 if previously active so test is idempotent
    const reqBillBtn = page.locator('#posRequestBillBtn');
    if (await reqBillBtn.isEnabled()) {
      await reqBillBtn.click();
      await page.waitForTimeout(500);
      await table6Btn.click();
      await page.waitForTimeout(400);
    }

    // Add first item and verify cart total
    const firstAddBtn = page.locator('#productGrid article button', { hasText: 'Add' }).first();
    await firstAddBtn.click();
    await page.waitForTimeout(600);

    const cartTotalText = await page.locator('#posOrderTotalAmount').textContent();
    const numericTotal = Number((cartTotalText || '').replace(/[^\d.]/g, ''));
    expect(numericTotal).toBeGreaterThan(0);

    // 4. Go to Floor Plan (/tables) on Mobile viewport (OnePlus 12R) and inspect Table 06 styling & billed value
    await page.setViewportSize({ width: 412, height: 915 });
    await page.goto('http://localhost:4200/tables');
    await page.waitForLoadState('domcontentloaded');

    const occupiedCard = page.locator('#tableCard_6');
    await expect(occupiedCard).toBeVisible();
    await expect(occupiedCard).toHaveAttribute('data-table-status', 'Occupied');

    // Check dark background (#182232 -> rgb(24, 34, 50)) and light font (#ffffff -> rgb(255, 255, 255))
    const cardBg = await occupiedCard.evaluate(el => window.getComputedStyle(el).backgroundColor);
    expect(cardBg).toBe('rgb(24, 34, 50)');

    const titleEl = occupiedCard.locator('h4');
    const titleColor = await titleEl.evaluate(el => window.getComputedStyle(el).color);
    expect(titleColor).toBe('rgb(255, 255, 255)');
    await expect(titleEl).toHaveText('Table 06');

    // Verify full table name is not clipped/truncated and no #ORD- order ID is shown
    const isNotClipped = await titleEl.evaluate(el => el.scrollWidth <= el.clientWidth + 1);
    expect(isNotClipped).toBeTruthy();
    await expect(occupiedCard).not.toContainText('#ORD-');

    // Verify card is square (width approximately equals height)
    const box = (await occupiedCard.boundingBox())!;
    expect(Math.abs(box.width - box.height)).toBeLessThanOrEqual(4);

    // Verify billed value is shown and matches the active order amount
    const billedEl = page.locator('#tableBilledValue_6');
    await expect(billedEl).toBeVisible();
    await expect(billedEl).toContainText(`₹ ${numericTotal}`);

    // 5. Verify a Free table (e.g., Table 07 if free) has light background & dark font
    const freeCards = page.locator('[id^="tableCard_"][data-table-status="Free"]');
    if ((await freeCards.count()) > 0) {
      const firstFree = freeCards.first();
      const freeTitleColor = await firstFree.locator('h4').evaluate(el => window.getComputedStyle(el).color);
      // Slate-900: rgb(15, 23, 42)
      expect(freeTitleColor).toBe('rgb(15, 23, 42)');
    }

    // Cleanup Table 06 so we leave hall clean
    await page.goto('http://localhost:4200/pos');
    await page.getByRole('button', { name: 'Table 06', exact: true }).click();
    await page.waitForTimeout(400);
    await page.locator('#mobileCartTabBtn').click();
    await page.waitForTimeout(200);
    if (await page.locator('#posRequestBillBtn').isEnabled()) {
      await page.locator('#posRequestBillBtn').click();
      await page.waitForTimeout(400);
    }
  });

});
