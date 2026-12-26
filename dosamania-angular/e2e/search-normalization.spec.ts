import { test, expect } from '@playwright/test';

test.describe('Flexible Search Normalization (POS & Takeaway)', () => {
  const mockCategories = [
    { id: 1, name: 'SPECIAL ITEMS', sortOrder: 1, productCount: 3 }
  ];
  const mockProducts = [
    { id: 101, name: 'RAJA RANI', price: 220, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true },
    { id: 102, name: 'RAJA_RANI_SPECIAL', price: 260, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true },
    { id: 103, name: 'RAJA-rani-DELUXE', price: 290, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true },
    { id: 104, name: 'MASALA DOSA', price: 120, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true }
  ];

  test.beforeEach(async ({ page }) => {
    await page.route('**/api/tables', route => route.fulfill({ json: [{ id: 1, name: 'Table 01', status: 'Free', activeOrderId: null, activeItemCount: 0 }] }));
    await page.route('**/api/categories', route => route.fulfill({ json: mockCategories }));
    await page.route('**/api/products', route => route.fulfill({ json: mockProducts }));
    await page.route('**/api/orders/table/*', route => route.fulfill({ json: null }));
    await page.route('**/api/orders/takeaway/active', route => route.fulfill({ json: null }));
    await page.route('**/api/orders/*/items', route =>
      route.fulfill({
        json: {
          id: 99,
          diningTableId: 1,
          tableName: 'Table 01',
          status: 'Open',
          createdAt: new Date().toISOString(),
          updatedAt: null,
          items: [
            {
              id: 1,
              productId: 103,
              productName: 'RAJA-rani-DELUXE',
              categoryName: 'SPECIAL ITEMS',
              quantity: 1,
              unitPrice: 290,
              lineTotal: 290,
              note: null,
              isParcel: false
            }
          ],
          subtotal: 290
        }
      })
    );
    await page.route('**/api/orders', route => {
      if (route.request().method() === 'POST') {
        return route.fulfill({
          json: {
            id: 99,
            diningTableId: 1,
            tableName: 'Table 01',
            status: 'Open',
            createdAt: new Date().toISOString(),
            updatedAt: null,
            items: [],
            subtotal: 0
          }
        });
      }
      return route.fulfill({ json: [] });
    });
    await page.route('**/api/bills**', route => route.fulfill({ json: [] }));
  });

  test('POS Terminal search ignores spaces, underscores, dashes, and trims, and clears after adding item', async ({ page }) => {
    await page.goto('/pos');
    await page.waitForLoadState('networkidle');

    const cards = page.locator('#productGrid article');
    await expect(cards).toHaveCount(4);

    const searchInput = page.locator('#posSearchInput');
    await expect(searchInput).toBeVisible();

    await searchInput.fill('  rajarani  ');
    await expect(cards).toHaveCount(3);

    await searchInput.fill('raja_rani-deluxe');
    await expect(cards).toHaveCount(1);
    await expect(cards.first()).toContainText('RAJA-rani-DELUXE');

    // Adding an item clears the POS search bar automatically
    await cards.first().locator('button', { hasText: 'Add' }).click();
    await expect(searchInput).toHaveValue('');
    await expect(cards).toHaveCount(4);
  });

  test('Direct Takeaway modal search ignores spaces, underscores, dashes, and trims, and clears after adding item', async ({ page }) => {
    await page.goto('/billing');
    await page.waitForLoadState('networkidle');

    await page.locator('#openTakeawayModalBtn').click();
    const takeawaySearch = page.locator('#takeawaySearchInput');
    await expect(takeawaySearch).toBeVisible();

    await takeawaySearch.fill('  rajarani  ');
    await expect(page.getByText('RAJA RANI', { exact: true })).toBeVisible();
    await expect(page.getByText('RAJA_RANI_SPECIAL', { exact: true })).toBeVisible();
    await expect(page.getByText('RAJA-rani-DELUXE', { exact: true })).toBeVisible();
    await expect(page.getByText('MASALA DOSA', { exact: true })).not.toBeVisible();

    // Verify single-row search results do not stretch vertically across the modal
    await takeawaySearch.fill('masaladosa');
    const takeawayCards = page.locator('#takeawayProductGrid > div[class*="rounded-xl"]');
    await expect(takeawayCards).toHaveCount(1);
    const cardBox = await takeawayCards.first().boundingBox();
    expect(cardBox).not.toBeNull();
    expect(cardBox!.height).toBeLessThan(180);

    // Adding an item clears the Direct Takeaway search bar automatically
    await takeawayCards.first().locator('button', { hasText: 'Add' }).click();
    await expect(takeawaySearch).toHaveValue('');
    await expect(takeawayCards).toHaveCount(4);
  });
});
