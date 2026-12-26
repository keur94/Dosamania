import { test, expect, Page } from '@playwright/test';

// Minimal 1x1 valid PNG as base64 buffer for Playwright setInputFiles
const TINY_PNG_1 = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAoAAAAKCAYAAACNMs+9AAAAFUlEQVR42mNk+M9Qz0AEYBxVSF+FAAhKDveksOjmAAAAAElFTkSuQmCC',
  'base64'
);
const TINY_PNG_2 = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAoAAAAKCAYAAACNMs+9AAAAFklEQVR42mP8z8BQz0AEYBxVSF+FABJADvekmRE6AAAAAElFTkSuQmCC',
  'base64'
);

async function login(page: Page, username: string, password: string) {
  await page.goto('http://localhost:4200/login');
  await page.evaluate(() => localStorage.clear());
  await page.reload();
  await page.locator('#usernameInput').fill(username);
  await page.locator('#passwordInput').fill(password);
  await page.locator('#loginSubmitBtn').click();
}

test.describe('UPI QR Scanner Configuration & Billing Payment Display', () => {
  const createdNames = [
    'E2E Counter GPay',
    'E2E PhonePe Stand',
    'E2E Paytm Counter',
    'E2E Paytm Main Desk',
    'E2E Backup BHIM'
  ];

  async function cleanupTestQrs(request: any) {
    try {
      const loginRes = await request.post('http://localhost:5000/api/auth/login', {
        data: { username: 'Krips@Dosamania', password: '9925133638' }
      });
      if (!loginRes.ok()) return;
      const { token } = await loginRes.json();
      const listRes = await request.get('http://localhost:5000/api/upiqrcodes', {
        headers: { Authorization: `Bearer ${token}` }
      });
      if (!listRes.ok()) return;
      const items = await listRes.json();
      for (const qr of items) {
        if (createdNames.includes(qr.name)) {
          await request.delete(`http://localhost:5000/api/upiqrcodes/${qr.id}`, {
            headers: { Authorization: `Bearer ${token}` }
          });
        }
      }
    } catch {
      // Ignore cleanup errors if backend isn't reachable
    }
  }

  test.beforeAll(async ({ request }) => {
    await cleanupTestQrs(request);
  });

  test.afterAll(async ({ request }) => {
    await cleanupTestQrs(request);
  });

  test('SuperAdmin configures 4+ UPI QR scanners with radio select, active/inactive, update, and Billing displays selected QR on Pay UPI', async ({ page }) => {
    await login(page, 'Krips@Dosamania', '9925133638');
    await page.waitForURL('**/dashboard');

    // Navigate to UPI QR Scanners page via sidebar
    const navLink = page.locator('aside a[routerLink="/upi-qr"]');
    await expect(navLink).toBeVisible();
    await navLink.click();
    await page.waitForURL('**/upi-qr');
    await expect(page.locator('h1:has-text("UPI QR Scanners")')).toBeVisible();

    // Helper to add a QR scanner via the UI dialog
    const addScanner = async (name: string, pngBuffer: Buffer) => {
      await page.locator('#addUpiQrBtn').click();
      await expect(page.locator('#upiQrFormDialog')).toBeVisible();
      await page.locator('#qrNameInput').fill(name);
      await page.locator('#qrImageFileInput').setInputFiles({
        name: `${name.replace(/\s+/g, '_')}.png`,
        mimeType: 'image/png',
        buffer: pngBuffer
      });
      await expect(page.locator('#qrFormPreviewImg')).toBeVisible();
      await page.locator('#saveUpiQrBtn').click();
      await expect(page.locator('#upiQrFormDialog')).not.toBeVisible();
      await expect(page.locator('#upiQrGrid article', { hasText: name })).toBeVisible();
    };

    // Add 4 scanners (>3 scanners requirement)
    await addScanner('E2E Counter GPay', TINY_PNG_1);
    await addScanner('E2E PhonePe Stand', TINY_PNG_2);
    await addScanner('E2E Paytm Counter', TINY_PNG_1);
    await addScanner('E2E Backup BHIM', TINY_PNG_2);

    // Radio select 'E2E PhonePe Stand' -> verify ONLY ONE radio is checked
    const phonePeCard = page.locator('#upiQrGrid article', { hasText: 'E2E PhonePe Stand' });
    const phonePeRadio = phonePeCard.locator('input[type="radio"]');
    await phonePeRadio.check();
    await expect(phonePeRadio).toBeChecked();

    const gpayCard = page.locator('#upiQrGrid article', { hasText: 'E2E Counter GPay' });
    await expect(gpayCard.locator('input[type="radio"]')).not.toBeChecked();
    await expect(page.locator('#selectedUpiQrName')).toHaveText('E2E PhonePe Stand');

    // Edit 'E2E Paytm Counter' -> rename to 'E2E Paytm Main Desk'
    const paytmCard = page.locator('#upiQrGrid article', { hasText: 'E2E Paytm Counter' });
    await paytmCard.locator('button[id^="editQrBtn_"]').click();
    await expect(page.locator('#upiQrFormDialog')).toBeVisible();
    await page.locator('#qrNameInput').fill('E2E Paytm Main Desk');
    await page.locator('#saveUpiQrBtn').click();
    await expect(page.locator('#upiQrFormDialog')).not.toBeVisible();
    const renamedPaytmCard = page.locator('#upiQrGrid article', { hasText: 'E2E Paytm Main Desk' });
    await expect(renamedPaytmCard).toBeVisible();

    // Set 'E2E PhonePe Stand' Inactive -> radio becomes disabled & unchecked
    await phonePeCard.locator('button[id^="toggleQrActiveBtn_"]').click();
    await expect(phonePeCard).toContainText('Inactive');
    await expect(phonePeCard.locator('input[type="radio"]')).toBeDisabled();
    await expect(phonePeCard.locator('input[type="radio"]')).not.toBeChecked();

    // Reactivate 'E2E PhonePe Stand' and radio-select 'E2E Paytm Main Desk'
    await phonePeCard.locator('button[id^="toggleQrActiveBtn_"]').click();
    await expect(phonePeCard).toContainText('Active');
    await renamedPaytmCard.locator('input[type="radio"]').check();
    await expect(renamedPaytmCard.locator('input[type="radio"]')).toBeChecked();
    await expect(page.locator('#selectedUpiQrName')).toHaveText('E2E Paytm Main Desk');

    // Go to Billing and verify clicking 'Pay UPI' shows the selected QR scanner on screen
    await page.goto('http://localhost:4200/billing');
    await page.waitForLoadState('domcontentloaded');

    // Create a direct takeaway bill to settle via UPI
    await page.locator('#openTakeawayModalBtn').click();
    await page.waitForTimeout(300);
    await page.locator('button:has-text("Add")').first().click();
    await page.locator('#placeTakeawayOrderBtn').click();
    await page.waitForTimeout(500);

    await page.locator('button', { hasText: 'Enter Amount & Settle' }).first().click();
    await expect(page.locator('button', { hasText: 'Pay UPI' })).toBeVisible();
    await page.locator('button', { hasText: 'Pay UPI' }).click();

    // Verify UPI QR Payment modal appears with scanner name & QR image
    const qrDialog = page.locator('#upiQrPaymentDialog');
    await expect(qrDialog).toBeVisible();
    await expect(page.locator('#upiQrScannerName')).toHaveText('E2E Paytm Main Desk');
    await expect(page.locator('#upiQrPaymentImage')).toBeVisible();
    await expect(page.locator('#upiQrPayableAmount')).toContainText('₹');

    // Confirm UPI Payment
    await page.locator('#confirmUpiPaymentBtn').click();
    await expect(qrDialog).not.toBeVisible();
  });
});
