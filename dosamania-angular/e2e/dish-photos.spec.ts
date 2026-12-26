import { test, expect } from '@playwright/test';

test.describe('Menu Photos & Local Memory Photo Upload Tests', () => {

  test('Menu Photos: Existing dishes display food photos properly in Menu Management and POS', async ({ page }) => {
    // 1. Visit Menu Management
    await page.goto('/menu');
    await page.waitForLoadState('domcontentloaded');

    // Verify first dish card has an image rendered
    const firstDishCard = page.locator('[id^="dishCard_"]').first();
    await expect(firstDishCard).toBeVisible();

    const dishImg = firstDishCard.locator('img').first();
    await expect(dishImg).toBeVisible();

    // Verify image has loaded successfully (naturalWidth > 0 and src contains images/dishes)
    await page.waitForFunction(() => {
      const img = document.querySelector('[id^="dishCard_"] img') as HTMLImageElement;
      return img && img.complete && img.naturalWidth > 0;
    }, { timeout: 10000 });

    const imgSrc = await dishImg.getAttribute('src');
    expect(imgSrc).toBeTruthy();

    // 2. Visit POS Terminal
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    const firstPosItem = page.locator('#productGrid article').first();
    await expect(firstPosItem).toBeVisible();

    const posImg = firstPosItem.locator('img').first();
    await expect(posImg).toBeVisible();

    await page.waitForFunction(() => {
      const img = document.querySelector('#productGrid article img') as HTMLImageElement;
      return img && img.complete && img.naturalWidth > 0;
    }, { timeout: 10000 });
  });

  test('Add Dish with Local Memory Photo Upload: Adds dish with image and verifies it renders', async ({ page }) => {
    await page.goto('/menu');
    await page.waitForLoadState('domcontentloaded');

    // Click "+ Add New Dish"
    const addDishBtn = page.locator('#addNewDishBtn');
    await expect(addDishBtn).toBeVisible();
    await addDishBtn.click();
    await page.waitForTimeout(400);

    // Verify product modal is open
    await expect(page.locator('#dishNameInput')).toBeVisible();

    // Fill dish details
    const uniqueDishName = `Special Dosa ${Date.now()}`;
    await page.locator('#dishNameInput').fill(uniqueDishName);
    await page.locator('#dishPriceInput').fill('280');

    // Verify local device upload button and file input exist
    const uploadBtn = page.locator('#uploadDevicePhotoBtn');
    await expect(uploadBtn).toBeVisible();
    await expect(uploadBtn).toContainText('Upload Photo from Local Memory / Device');

    const fileInput = page.locator('#localImageFileInput');
    await expect(fileInput).toBeAttached();

    // Create a 1x1 base64 png buffer to simulate local file upload
    const testImageBuffer = Buffer.from(
      'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==',
      'base64'
    );

    // Upload local file
    await fileInput.setInputFiles({
      name: 'local_test_dish.png',
      mimeType: 'image/png',
      buffer: testImageBuffer
    });
    await page.waitForTimeout(600);

    // Verify preview is active with local memory image (data:image/jpeg;base64)
    const previewImg = page.locator('#dishPhotoPreviewImg');
    await expect(previewImg).toBeVisible();
    const previewSrc = await previewImg.getAttribute('src');
    expect(previewSrc).toContain('data:image/');

    // Save the new dish
    await page.locator('#saveDishBtn').click();
    await page.waitForTimeout(1000);

    // Search for the new dish in menu management
    await page.locator('#dishSearchInput').fill(uniqueDishName);
    await page.waitForTimeout(500);

    // Verify newly added dish card shows the uploaded image
    const newDishCard = page.locator('[id^="dishCard_"]', { hasText: uniqueDishName }).first();
    await expect(newDishCard).toBeVisible();
    const uploadedCardImg = newDishCard.locator('img').first();
    await expect(uploadedCardImg).toBeVisible();
    const cardImgSrc = await uploadedCardImg.getAttribute('src');
    expect(cardImgSrc).toContain('data:image/');

    // Also verify it renders in POS Terminal
    await page.goto('/pos');
    await page.waitForLoadState('domcontentloaded');

    // Search for the dish in POS
    await page.locator('#posSearchInput').fill(uniqueDishName);
    await page.waitForTimeout(500);

    const posDishArticle = page.locator('#productGrid article', { hasText: uniqueDishName }).first();
    await expect(posDishArticle).toBeVisible();
    const posDishImg = posDishArticle.locator('img').first();
    await expect(posDishImg).toBeVisible();
    expect(await posDishImg.getAttribute('src')).toContain('data:image/');
  });

  test('Preset Photo Selection and Remove Photo functionality', async ({ page }) => {
    await page.goto('/menu');
    await page.waitForLoadState('domcontentloaded');

    await page.locator('#addNewDishBtn').click();
    await page.waitForTimeout(400);

    // Click on "Mysore" preset button
    const mysorePreset = page.locator('button img[alt="Mysore"]').first();
    await mysorePreset.click();
    await page.waitForTimeout(300);

    // Verify input value is set to mysore_dosa.jpg
    await expect(page.locator('#dishImageUrlInput')).toHaveValue('/images/dishes/mysore_dosa.jpg');

    // Click "Remove Photo" button
    const clearBtn = page.locator('#clearDishPhotoBtn');
    await expect(clearBtn).toBeVisible();
    await clearBtn.click();
    await page.waitForTimeout(200);

    // Verify input value is cleared
    await expect(page.locator('#dishImageUrlInput')).toHaveValue('');

    await page.locator('button', { hasText: 'Cancel' }).click();
  });
});
