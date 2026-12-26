import { test, expect } from '@playwright/test';

test.describe('Delivery Status, Cash/UPI Separation & Mobile Search Tests', () => {

  test('Delivery Tracking: Partial delivery (2 of 3 served) and full delivery (3 of 3 served)', async ({ page }) => {
    page.on('dialog', async dialog => {
      await dialog.accept();
    });

    // 1. Open POS Terminal
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    // Select Table 05
    const tableBtn = page.getByRole('button', { name: 'Table 05', exact: true });
    await expect(tableBtn).toBeVisible();
    await tableBtn.click();
    await page.waitForTimeout(400);

    const reqBillBtn = page.locator('#posRequestBillBtn');
    if (await reqBillBtn.isEnabled()) {
      await reqBillBtn.click();
      await page.waitForTimeout(500);
      await tableBtn.click();
      await page.waitForTimeout(400);
    }

    // Add first item (qty 1)
    const firstAddBtn = page.locator('#productGrid article button', { hasText: 'Add' }).first();
    await firstAddBtn.click();
    await page.waitForTimeout(500);

    // Increase qty to 3 using "+" button in cart
    const qtyAddBtn = page.locator('[id^="itemQtyAddBtn_"]').first();
    await qtyAddBtn.click();
    await page.waitForTimeout(500);
    await qtyAddBtn.click();
    await page.waitForTimeout(500);

    // Verify quantity in cart is 3
    await expect(page.locator('#posOrderLineItems')).toContainText('3');

    // Delivery initial state: 0/3 Served
    const deliveryBtn = page.locator('[id^="deliveryBtn_"]').first();
    await expect(deliveryBtn).toBeVisible();
    await expect(deliveryBtn).toContainText('0/3');

    // Click "+" stepper for delivery to deliver 1 portion -> 1/3
    const stepperAdd = page.locator('#posOrderLineItems button[title="Increase delivered count"]').first();
    await stepperAdd.click();
    await page.waitForTimeout(600);
    await expect(deliveryBtn).toContainText('1/3');

    // Click "+" stepper again to deliver 2nd portion -> 2/3 Served (Partial Delivery)
    await stepperAdd.click();
    await page.waitForTimeout(600);
    await expect(deliveryBtn).toContainText('2/3 Served');

    // Click "All ✓" button to deliver the remaining portion -> 3/3 Delivered
    const allBtn = page.locator('#posOrderLineItems button:has-text("All ✓")').first();
    await expect(allBtn).toBeVisible();
    await allBtn.click();
    await page.waitForTimeout(600);

    // Verify status is now fully delivered
    await expect(deliveryBtn).toContainText('3/3 Delivered ✓');
  });

  test('Billing: Pay Card is removed, only Pay Cash and Pay UPI exist', async ({ page }) => {
    page.on('dialog', async dialog => {
      await dialog.accept();
    });

    // 1. Go to POS Table 06 and add an item
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const table6Btn = page.getByRole('button', { name: 'Table 06', exact: true });
    await table6Btn.click();
    await page.waitForTimeout(400);

    const reqBillBtn = page.locator('#posRequestBillBtn');
    if (await reqBillBtn.isEnabled()) {
      await reqBillBtn.click();
      await page.waitForTimeout(500);
      await table6Btn.click();
      await page.waitForTimeout(400);
    }

    await page.locator('#productGrid article button', { hasText: 'Add' }).first().click();
    await page.waitForTimeout(500);

    // Request bill
    await reqBillBtn.click();
    await page.waitForTimeout(600);

    // 2. Go to Billing desk
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await page.locator('#tabNeedToPay').click();
    await page.waitForTimeout(500);

    // If "Generate Bill" button is present, click it
    const genBillBtn = page.locator('button', { hasText: 'Generate Bill' }).first();
    if (await genBillBtn.isVisible()) {
      await genBillBtn.click();
      await page.waitForTimeout(700);
    }

    // Open settle modal
    const settleBtn = page.locator('button', { hasText: 'Enter Amount & Settle' }).first();
    await settleBtn.click();
    await page.waitForTimeout(400);

    // Verify Pay Cash and Pay UPI exist
    await expect(page.locator('button', { hasText: 'Pay Cash' })).toBeVisible();
    await expect(page.locator('button', { hasText: 'Pay UPI' })).toBeVisible();

    // Verify Pay Card does NOT exist!
    await expect(page.locator('button', { hasText: 'Pay Card' })).toHaveCount(0);

    // Settle with UPI (opens UPI QR screen, then confirm payment)
    await page.locator('button', { hasText: 'Pay UPI' }).click();
    await expect(page.locator('#upiQrPaymentDialog')).toBeVisible();
    await page.locator('#confirmUpiPaymentBtn').click();
    await page.waitForTimeout(700);
  });

  test('Dashboard: Cash and UPI collections are displayed separately', async ({ page }) => {
    await page.goto('/dashboard');
    await page.waitForLoadState('domcontentloaded');

    // Verify Cash and UPI collection cards exist
    await expect(page.locator('text=Cash Collection')).toBeVisible();
    await expect(page.locator('text=UPI Collection')).toBeVisible();
    await expect(page.locator('text=Cash In Drawer')).toBeVisible();
    await expect(page.locator('text=Online QR / Bank')).toBeVisible();
  });

  test('Mobile Search: Keyboard hide button exists and can be tapped', async ({ page }) => {
    // Set viewport to mobile size
    await page.setViewportSize({ width: 375, height: 667 });

    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    // Tap search toggle
    const searchToggle = page.locator('#mobileSearchToggleBtn');
    await expect(searchToggle).toBeVisible();
    await searchToggle.click();
    await page.waitForTimeout(300);

    // Verify mobile search input is displayed
    const mobileInput = page.locator('#posMobileSearchInput');
    await expect(mobileInput).toBeVisible();

    // Type search query
    await mobileInput.fill('Dosa');
    await page.waitForTimeout(300);

    // Verify keyboard hide button exists
    const hideBtn = page.locator('button[aria-label="Hide keyboard"]');
    await expect(hideBtn).toBeVisible();
    await hideBtn.click();
    await page.waitForTimeout(200);

    // Clear search
    const clearBtn = page.locator('button[aria-label="Clear search"]');
    await expect(clearBtn).toBeVisible();
    await clearBtn.click();
    await page.waitForTimeout(200);
  });
});
