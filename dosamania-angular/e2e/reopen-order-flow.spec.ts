import { test, expect } from '@playwright/test';

test.describe('Cashier Send to Captain / Reopen Order Flow & Edge Case Tests', () => {

  test('Normal Flow: Reopen unpaid bill, add extra item on table, and re-bill', async ({ page }) => {
    page.on('dialog', async dialog => {
      await dialog.accept();
    });

    // 1. Open POS and select Table 01
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const table1Btn = page.getByRole('button', { name: 'Table 01', exact: true });
    await expect(table1Btn).toBeVisible();
    await table1Btn.click();
    await page.waitForTimeout(400);

    const reqBillBtn = page.locator('#posRequestBillBtn');
    if (await reqBillBtn.isEnabled()) {
      await reqBillBtn.click();
      await page.waitForTimeout(500);
      await table1Btn.click();
      await page.waitForTimeout(400);
    }

    // Add first item
    const firstAddBtn = page.locator('#productGrid article button', { hasText: 'Add' }).first();
    await firstAddBtn.click();
    await page.waitForTimeout(500);

    await expect(reqBillBtn).toBeEnabled();
    await reqBillBtn.click();
    await page.waitForTimeout(600);

    // 2. Navigate to Billing Desk
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await page.locator('#tabNeedToPay').click();
    await page.waitForTimeout(500);

    // Generate Bill for Table 01 if pending
    const genBillBtn = page.locator('button', { hasText: 'Generate Bill' }).first();
    if (await genBillBtn.isVisible()) {
      await genBillBtn.click();
      await page.waitForTimeout(700);
    }

    // Click Send to Captain on the unpaid bill
    const captainBtn = page.locator('button[title*="Send bill back to Captain"]').first();
    await expect(captainBtn).toBeVisible();
    await captainBtn.click();
    await page.waitForTimeout(700);

    // 3. Return to POS: Table 01 should be occupied again and contain the previous item
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    await table1Btn.click();
    await page.waitForTimeout(500);

    // Item should be intact in the cart
    await expect(page.locator('#posOrderLineItems')).toBeVisible();
    const cartItems = page.locator('#posOrderLineItems > div');
    const initialItemCount = await cartItems.count();
    expect(initialItemCount).toBeGreaterThanOrEqual(1);

    // Add another dish to Table 01
    const secondAddBtn = page.locator('#productGrid article button', { hasText: 'Add' }).nth(2);
    await secondAddBtn.click();
    await page.waitForTimeout(500);

    expect(await page.locator('#posOrderLineItems > div').count()).toBeGreaterThan(initialItemCount);

    // Re-request bill
    await reqBillBtn.click();
    await page.waitForTimeout(600);

    // 4. Back to billing to settle
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await page.locator('#tabNeedToPay').click();
    await page.waitForTimeout(500);

    const genBillAgain = page.locator('button', { hasText: 'Generate Bill' }).first();
    if (await genBillAgain.isVisible()) {
      await genBillAgain.click();
      await page.waitForTimeout(700);
    }

    const settleBtn = page.locator('button', { hasText: 'Enter Amount & Settle' }).first();
    await settleBtn.click();
    await page.waitForTimeout(400);

    // Pay cash
    await page.locator('button', { hasText: 'Pay Cash' }).click();
    await page.waitForTimeout(600);
  });

  test('Edge Case: Table re-allotted before cashier sends bill back -> creates (Reopened) dummy table', async ({ page }) => {
    page.on('dialog', async dialog => {
      await dialog.accept();
    });

    // 1. Go to POS, Table 02
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const table2Btn = page.getByRole('button', { name: 'Table 02', exact: true });
    await expect(table2Btn).toBeVisible();
    await table2Btn.click();
    await page.waitForTimeout(400);

    const reqBillBtn = page.locator('#posRequestBillBtn');
    if (await reqBillBtn.isEnabled()) {
      await reqBillBtn.click();
      await page.waitForTimeout(500);
      await table2Btn.click();
      await page.waitForTimeout(400);
    }

    // Add item for original Table 02 guests
    await page.locator('#productGrid article button', { hasText: 'Add' }).first().click();
    await page.waitForTimeout(500);

    // Captain requests bill
    await reqBillBtn.click();
    await page.waitForTimeout(600);

    // 2. Cashier generates the bill for Table 02
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await page.locator('#tabNeedToPay').click();
    await page.waitForTimeout(500);

    const genBillBtn = page.locator('button', { hasText: 'Generate Bill' }).first();
    if (await genBillBtn.isVisible()) {
      await genBillBtn.click();
      await page.waitForTimeout(700);
    }

    // Unpaid bill exists
    await expect(page.locator('button[title*="Send bill back to Captain"]').first()).toBeVisible();

    // 3. EDGE CASE: In POS, Captain seats NEW guests on Table 02 and opens a fresh active order!
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');
    await table2Btn.click();
    await page.waitForTimeout(400);

    // Add a new item for the new guests on Table 02
    await page.locator('#productGrid article button', { hasText: 'Add' }).nth(1).click();
    await page.waitForTimeout(500);

    // 4. Now Cashier sends the PREVIOUS bill back to Captain!
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await page.locator('#tabNeedToPay').click();
    await page.waitForTimeout(500);

    const captainBtn = page.locator('button[title*="Send bill back to Captain"]').first();
    await captainBtn.click();
    await page.waitForTimeout(800);

    // 5. Verify the temporary table "Table 02 (Reopened)" is created and accessible in POS!
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const reopenedTableBtn = page.locator('#posTableSelectorStrip button', { hasText: 'Table 02 (Reopened)' }).first();
    await expect(reopenedTableBtn).toBeVisible();

    // Select the reopened table
    await reopenedTableBtn.click();
    await page.waitForTimeout(500);

    await expect(page.locator('#posOrderLineItems')).toBeVisible();

    // Add extra item for previous guest
    await page.locator('#productGrid article button', { hasText: 'Add' }).nth(3).click();
    await page.waitForTimeout(500);

    // Request bill for the reopened table -> moves back to cashier and removes temporary table from POS
    await reqBillBtn.click();
    await page.waitForTimeout(600);
    await expect(page.locator('#posTableSelectorStrip button', { hasText: 'Table 02 (Reopened)' })).toHaveCount(0);

    // 6. Settle the reopened table in Billing Desk
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await page.locator('#tabNeedToPay').click();
    await page.waitForTimeout(500);

    // Generate bill for Table 02 (Reopened)
    const genBillReopened = page.locator('div', { hasText: 'Table 02 (Reopened)' }).locator('button', { hasText: 'Generate Bill' }).first();
    if (await genBillReopened.isVisible()) {
      await genBillReopened.click();
      await page.waitForTimeout(700);
    }

    await page.locator('button', { hasText: 'Enter Amount & Settle' }).first().click();
    await page.waitForTimeout(400);

    // Settle via UPI (opens UPI QR screen, then confirm payment)
    await page.locator('button', { hasText: 'Pay UPI' }).click();
    await expect(page.locator('#upiQrPaymentDialog')).toBeVisible();
    await page.locator('#confirmUpiPaymentBtn').click();
    await page.waitForTimeout(700);

    // 7. Verify temporary table "Table 02 (Reopened)" is removed from the active POS strip
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');
    await expect(page.locator('#posTableSelectorStrip button', { hasText: 'Table 02 (Reopened)' })).toHaveCount(0);
  });

  test('Multiple Reopened: Same occupied table reopened twice creates separate reopened tables, both visible in POS, and removing each on request bill', async ({ page }) => {
    page.on('dialog', async dialog => {
      await dialog.accept();
    });

    // 1. Go to POS and choose Table 03
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const table3Btn = page.getByRole('button', { name: 'Table 03', exact: true });
    await expect(table3Btn).toBeVisible();
    await table3Btn.click();
    await page.waitForTimeout(400);

    const reqBillBtn = page.locator('#posRequestBillBtn');
    if (await reqBillBtn.isEnabled()) {
      await reqBillBtn.click();
      await page.waitForTimeout(500);
      await table3Btn.click();
      await page.waitForTimeout(400);
    }

    // Step A: Order 1 for Table 03 (Dish 1)
    await page.locator('#productGrid article button', { hasText: 'Add' }).first().click();
    await page.waitForTimeout(500);
    await reqBillBtn.click();
    await page.waitForTimeout(600);

    // Step B: Order 2 for Table 03 (Dish 2)
    await table3Btn.click();
    await page.waitForTimeout(400);
    await page.locator('#productGrid article button', { hasText: 'Add' }).nth(1).click();
    await page.waitForTimeout(500);
    await reqBillBtn.click();
    await page.waitForTimeout(600);

    // Step C: Order 3 for Table 03 (Active guest sitting now at Table 03)
    await table3Btn.click();
    await page.waitForTimeout(400);
    await page.locator('#productGrid article button', { hasText: 'Add' }).nth(2).click();
    await page.waitForTimeout(500);
    // Leave Order 3 open on Table 03 so Table 03 remains Occupied!

    // Step D: Go to Billing Desk and reopen BOTH completed orders back to Captain
    await page.goto('/billing');
    await page.waitForLoadState('domcontentloaded');
    await page.locator('#tabNeedToPay').click();
    await page.waitForTimeout(500);

    // Find and reopen both completed orders specifically for Table 03 back to Captain
    const t3CaptainBtn1 = page.locator('div', { hasText: 'Table 03' }).locator('button[title*="back to Captain"]').first();
    await expect(t3CaptainBtn1).toBeVisible();
    await t3CaptainBtn1.click();
    await page.waitForTimeout(800);

    const t3CaptainBtn2 = page.locator('div', { hasText: 'Table 03' }).locator('button[title*="back to Captain"]').first();
    await expect(t3CaptainBtn2).toBeVisible();
    await t3CaptainBtn2.click();
    await page.waitForTimeout(800);

    // Step E: Go back to POS and verify BOTH reopened tables exist in POS!
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const reopened1Btn = page.locator('#posTableSelectorStrip button', { hasText: 'Table 03 (Reopened)' }).first();
    const reopened2Btn = page.locator('#posTableSelectorStrip button', { hasText: 'Table 03 (Reopened 2)' }).first();

    await expect(reopened1Btn).toBeVisible();
    await expect(reopened2Btn).toBeVisible();
    await expect(table3Btn).toBeVisible();

    // Verify they have distinct orders
    await reopened1Btn.click();
    await page.waitForTimeout(400);
    await expect(page.locator('#posOrderLineItems')).toBeVisible();

    await reopened2Btn.click();
    await page.waitForTimeout(400);
    await expect(page.locator('#posOrderLineItems')).toBeVisible();

    // Step F: Request bill for Table 03 (Reopened 2) -> must disappear from POS!
    await reqBillBtn.click();
    await page.waitForTimeout(600);
    await expect(page.locator('#posTableSelectorStrip button', { hasText: 'Table 03 (Reopened 2)' })).toHaveCount(0);

    // Table 03 (Reopened) is still present
    await expect(reopened1Btn).toBeVisible();

    // Step G: Request bill for Table 03 (Reopened) -> must also disappear from POS!
    await reopened1Btn.click();
    await page.waitForTimeout(400);
    await reqBillBtn.click();
    await page.waitForTimeout(600);

    // Both reopened tables must now be removed!
    await expect(page.locator('#posTableSelectorStrip button', { hasText: 'Table 03 (Reopened)' })).toHaveCount(0);
    await expect(page.locator('#posTableSelectorStrip button', { hasText: 'Table 03 (Reopened 2)' })).toHaveCount(0);

    // Step H: Check Floor Plan (/tables) -> neither reopened table should exist
    await page.goto('/tables');
    await page.waitForLoadState('domcontentloaded');
    await expect(page.locator('text=Table 03 (Reopened)')).toHaveCount(0);
    await expect(page.locator('text=Table 03 (Reopened 2)')).toHaveCount(0);
  });
});
