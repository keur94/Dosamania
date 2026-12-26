import { test, expect } from '@playwright/test';

test.describe('Mobile POS Table Selector Bar Visibility', () => {
  test.use({ viewport: { width: 390, height: 844 } });

  test.beforeEach(async ({ page }) => {
    const tables = Array.from({ length: 14 }, (_, idx) => ({
      id: idx + 1,
      name: `Table ${String(idx + 1).padStart(2, '0')}`,
      status: 'Free',
      activeOrderId: null,
      activeItemCount: 0,
      startedAt: null
    }));

    const orders: Record<number, any> = {};
    let nextOrderId = 500;

    await page.route('**/api/tables', route => route.fulfill({ json: tables }));
    await page.route('**/api/categories', route =>
      route.fulfill({ json: [{ id: 1, name: 'SPECIAL ITEMS', sortOrder: 1, productCount: 2 }] })
    );
    await page.route('**/api/products', route =>
      route.fulfill({
        json: [
          { id: 1, name: 'RAJA RANI', price: 220, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true },
          { id: 2, name: 'KAJU MYSORE', price: 280, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true }
        ]
      })
    );
    await page.route('**/api/orders', async route => {
      if (route.request().method() === 'POST') {
        const body = route.request().postDataJSON();
        const tid = body.diningTableId as number | null;
        const order = {
          id: ++nextOrderId,
          diningTableId: tid,
          tableName: tid ? `Table ${String(tid).padStart(2, '0')}` : 'Takeaway',
          status: 'Open',
          createdAt: new Date().toISOString(),
          updatedAt: null,
          items: [],
          subtotal: 0
        };
        if (tid) {
          orders[tid] = order;
          const tbl = tables.find(t => t.id === tid);
          if (tbl) {
            tbl.status = 'Occupied';
            tbl.activeOrderId = order.id;
          }
        }
        return route.fulfill({ json: order });
      }
      return route.fulfill({ json: Object.values(orders) });
    });
    await page.route('**/api/orders/table/*', route => {
      const id = Number(route.request().url().split('/').pop());
      return route.fulfill({ json: orders[id] ?? null });
    });
    await page.route('**/api/orders/takeaway/active', route => route.fulfill({ json: null }));
    await page.route('**/api/orders/*/items', async route => {
      const orderId = Number(route.request().url().split('/').slice(-2, -1)[0]);
      const body = route.request().postDataJSON();
      const order = Object.values(orders).find((o: any) => o.id === orderId);
      if (order) {
        const price = body.productId === 1 ? 220 : 280;
        const name = body.productId === 1 ? 'RAJA RANI' : 'KAJU MYSORE';
        order.items.push({
          id: order.items.length + 1,
          productId: body.productId,
          productName: name,
          categoryName: 'SPECIAL ITEMS',
          quantity: body.quantity ?? 1,
          unitPrice: price,
          lineTotal: price * (body.quantity ?? 1),
          note: null,
          isParcel: Boolean(body.isParcel)
        });
        order.subtotal = order.items.reduce((s: number, i: any) => s + i.lineTotal, 0);
      }
      return route.fulfill({ json: order });
    });
    await page.route('**/api/orders/*/complete', route => {
      const orderId = Number(route.request().url().split('/').slice(-2, -1)[0]);
      const order = Object.values(orders).find((o: any) => o.id === orderId);
      if (order) {
        order.status = 'Completed';
        if (order.diningTableId) {
          delete orders[order.diningTableId];
        }
      }
      return route.fulfill({ json: order });
    });
    await page.route('**/api/bills**', route => route.fulfill({ json: [] }));
  });

  test('Table bar remains visible across Menu, Cart, item entry, and Mobile Search', async ({ page }) => {
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const tableBar = page.locator('#posTableSelectorStrip');
    await expect(tableBar).toBeVisible();

    const assertTableBarVisibleInViewport = async () => {
      await expect(tableBar).toBeVisible();
      const box = await tableBar.boundingBox();
      expect(box).not.toBeNull();
      expect(box!.y).toBeGreaterThanOrEqual(50);
      expect(box!.y + box!.height).toBeLessThan(844 - 64);
      expect(box!.height).toBeGreaterThan(20);
      return box!;
    };

    await assertTableBarVisibleInViewport();

    // Select Table 05 and add an item
    const table5Pill = tableBar.locator('button[data-table-id="5"]');
    await table5Pill.scrollIntoViewIfNeeded();
    await table5Pill.click();
    await page.waitForTimeout(300);

    const firstAddBtn = page.locator('#productGrid article button', { hasText: 'Add' }).first();
    await expect(firstAddBtn).toBeVisible();
    await firstAddBtn.click();
    await page.waitForTimeout(400);

    // Table bar must still be visible after adding an item
    await assertTableBarVisibleInViewport();

    // Move to Order Cart tab via floating cart button
    const floatingCartBtn = page.locator('#mobileFloatingCartBtn');
    await expect(floatingCartBtn).toBeVisible();
    await floatingCartBtn.click();
    await page.waitForTimeout(300);

    // Table bar must STILL be visible on Order Cart tab without switching back to Menu tab
    await assertTableBarVisibleInViewport();
    await expect(page.locator('#posOrderInfo')).toContainText('Table 05');

    // Switch to Table 06 directly from the table bar while staying on Order Cart tab
    const table6Pill = tableBar.locator('button[data-table-id="6"]');
    await table6Pill.scrollIntoViewIfNeeded();
    await table6Pill.click();
    await page.waitForTimeout(300);
    await expect(page.locator('#posOrderInfo')).toContainText('Table 06');

    // Switch back to Table 05 and request bill
    await table5Pill.scrollIntoViewIfNeeded();
    await table5Pill.click();
    await page.waitForTimeout(300);
    await expect(page.locator('#posRequestBillBtn')).toBeEnabled();
    await page.locator('#posRequestBillBtn').click();
    await page.waitForTimeout(300);

    // Switch to Dishes Menu tab and open Mobile Search
    await page.locator('#mobileMenuTabBtn').click();
    await page.waitForTimeout(200);
    await page.locator('#mobileSearchToggleBtn').click();
    await page.waitForTimeout(200);

    const mobileSearchInput = page.locator('#posMobileSearchInput');
    await expect(mobileSearchInput).toBeVisible();
    await mobileSearchInput.fill('  rajarani  ');
    await page.waitForTimeout(200);
    await expect(page.locator('#productGrid article')).toHaveCount(1);

    // Verify mobile search bar does NOT cover the table selector strip
    const searchBox = await mobileSearchInput.boundingBox();
    const barBox = await assertTableBarVisibleInViewport();
    expect(searchBox).not.toBeNull();
    expect(barBox.y).toBeGreaterThanOrEqual(searchBox!.y + searchBox!.height);
  });
});
