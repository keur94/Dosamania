import { test, expect } from '@playwright/test';

test.describe('Table Dining Session Timing Feature', () => {

  test('Floor Plan Management displays Active Table Timings bar and elapsed badges', async ({ page }) => {
    // 1. Navigate to Floor Plan Management
    await page.goto('/tables');
    await page.waitForLoadState('domcontentloaded');

    // 2. Verify Active Table Timings placeholder section exists
    const timingsPlaceholder = page.locator('#tableTimingsPlaceholder');
    await expect(timingsPlaceholder).toBeVisible();

    // Verify Title and Subtitle in placeholder
    await expect(timingsPlaceholder.getByText('Active Table Timings')).toBeVisible();
    await expect(timingsPlaceholder.getByText('Time elapsed since first dish was ordered on each table.')).toBeVisible();

    // 3. Verify that active timed tables have timing chips
    const activeChips = timingsPlaceholder.locator('button[id^="tableTimerChip_"]');
    const chipCount = await activeChips.count();

    if (chipCount > 0) {
      // At least one table is occupied with items
      const firstChip = activeChips.first();
      await expect(firstChip).toBeVisible();
      // Should contain timer icon and duration
      await expect(firstChip.locator('.material-symbols-outlined')).toHaveText('schedule');

      // 4. Verify Map View node displays timer pill for occupied tables
      const mapCanvas = page.locator('#floorMapCanvas');
      await expect(mapCanvas).toBeVisible();

      // Check occupied table node in map
      const occupiedNode = mapCanvas.locator('[id^="tableMapNode_"]').filter({ hasText: '#ORD-' }).first();
      if (await occupiedNode.isVisible()) {
        const timerPill = occupiedNode.locator('.material-symbols-outlined', { hasText: 'timer' });
        await expect(timerPill).toBeVisible();
      }

      // 5. Switch to Grid View
      const gridBtn = page.locator('#viewModeGridBtn');
      await gridBtn.click();
      await page.waitForTimeout(400);

      // Verify grid card shows Seated time
      const seatedBadge = page.locator('text=Seated').first();
      await expect(seatedBadge).toBeVisible();
    }
  });

  test('Adding first item to a free table activates dining timer on Floor Plan', async ({ page }) => {
    // 1. Go to POS and find a free table (e.g. Table 04)
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const table4Btn = page.getByRole('button', { name: 'Table 04', exact: true });
    await expect(table4Btn).toBeVisible();
    await table4Btn.click();
    await page.waitForTimeout(400);

    // Add first item to Table 04
    const firstAddBtn = page.locator('#productGrid article button', { hasText: 'Add' }).first();
    await firstAddBtn.click();
    await page.waitForTimeout(600);

    // 2. Navigate to Floor Plan Management
    await page.goto('/tables');
    await page.waitForLoadState('domcontentloaded');

    // 3. Verify Table 04 appears in Active Table Timings bar
    const table4Chip = page.locator('#tableTimerChip_4');
    await expect(table4Chip).toBeVisible({ timeout: 5000 });
    await expect(table4Chip).toContainText('Table 04');
    // Timer should match duration pattern (e.g. < 1m or 3m)
    await expect(table4Chip).toHaveText(/Table 04.*(\d+m|< 1m)/);

    // 4. Verify Table 04 node on Map Canvas displays timer pill
    const table4Node = page.locator('#tableMapNode_4');
    await expect(table4Node).toBeVisible();
    await expect(table4Node.locator('.material-symbols-outlined', { hasText: 'timer' })).toBeVisible();
    await expect(table4Node).toHaveText(/.*(\d+m|< 1m).*/);

    // 5. Clicking Table 04 timing chip navigates back to POS with Table 04 selected
    await table4Chip.click();
    await page.waitForTimeout(500);
    expect(page.url()).toContain('/pos');
    await expect(page.locator('#posOrderInfo')).toContainText('Table 04');
  });

});
