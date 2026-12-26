import { test, expect } from '@playwright/test';

test.describe('Direct Takeaway Unpaid Workflow & Pending Order Details', () => {
  test('Direct Takeaway places unpaid bill into Need to be Paid, supports viewing details, editing items, and settling later', async ({ page }) => {
    const categories = [
      { id: 1, name: 'SPECIAL ITEMS', sortOrder: 1, productCount: 2 }
    ];
    const products = [
      { id: 101, name: 'RAJA RANI', price: 200, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true },
      { id: 102, name: 'MATKA DOSA', price: 300, categoryId: 1, categoryName: 'SPECIAL ITEMS', isActive: true }
    ];
    const bills: any[] = [];
    const orders: any[] = [
      {
        id: 42,
        diningTableId: 3,
        tableName: 'Table 03',
        customerName: null,
        status: 'Completed',
        createdAt: new Date().toISOString(),
        updatedAt: null,
        items: [
          {
            id: 1,
            productId: 102,
            productName: 'MATKA DOSA',
            categoryName: 'SPECIAL ITEMS',
            quantity: 1,
            unitPrice: 300,
            lineTotal: 300,
            note: 'Extra butter',
            isParcel: false
          }
        ],
        subtotal: 300
      }
    ];
    let nextBillId = 15;
    let nextOrderId = 43;

    await page.route('**/api/tables', route => route.fulfill({ json: [] }));
    await page.route('**/api/categories', route => route.fulfill({ json: categories }));
    await page.route('**/api/products', route => route.fulfill({ json: products }));
    await page.route('**/api/expenses**', route => route.fulfill({ json: [] }));
    await page.route('**/api/orders**', route => route.fulfill({ json: orders }));
    await page.route('**/api/bills**', route => route.fulfill({ json: bills }));
    await page.route('**/api/bills/direct-takeaway', async route => {
      const body = route.request().postDataJSON();
      const items = (body.items || []).map((reqItem: any, idx: number) => {
        const prod = products.find(p => p.id === reqItem.productId)!;
        return {
          id: idx + 1,
          productId: prod.id,
          productName: prod.name,
          categoryName: prod.categoryName,
          quantity: reqItem.quantity,
          unitPrice: prod.price,
          lineTotal: prod.price * reqItem.quantity,
          note: null,
          isParcel: true
        };
      });
      const subtotal = items.reduce((s: number, i: any) => s + i.lineTotal, 0);
      const newBill = {
        id: ++nextBillId,
        orderId: ++nextOrderId,
        diningTableId: null,
        tableName: 'Takeaway',
        customerName: body.customerName || null,
        subtotal,
        tax: 0,
        totalAmount: subtotal,
        isPaid: Boolean(body.isPaid),
        paymentMethod: null,
        amountReceived: null,
        paidAt: null,
        createdAt: new Date().toISOString(),
        items
      };
      bills.unshift(newBill);
      return route.fulfill({ json: newBill });
    });
    await page.route('**/api/bills/*/takeaway-items', async route => {
      const billId = Number(route.request().url().split('/').slice(-2, -1)[0]);
      const body = route.request().postDataJSON();
      const bill = bills.find(b => b.id === billId);
      if (bill) {
        bill.customerName = body.customerName || null;
        bill.items = (body.items || []).map((reqItem: any, idx: number) => {
          const prod = products.find(p => p.id === reqItem.productId)!;
          return {
            id: idx + 10,
            productId: prod.id,
            productName: prod.name,
            categoryName: prod.categoryName,
            quantity: reqItem.quantity,
            unitPrice: prod.price,
            lineTotal: prod.price * reqItem.quantity,
            note: null,
            isParcel: true
          };
        });
        const subtotal = bill.items.reduce((s: number, i: any) => s + i.lineTotal, 0);
        bill.subtotal = subtotal;
        bill.totalAmount = subtotal;
      }
      return route.fulfill({ json: bill });
    });
    await page.route('**/api/bills/*/pay', async route => {
      const billId = Number(route.request().url().split('/').slice(-2, -1)[0]);
      const body = route.request().postDataJSON();
      const bill = bills.find(b => b.id === billId);
      if (bill) {
        bill.isPaid = true;
        bill.paymentMethod = body.paymentMethod;
        bill.amountReceived = body.amountReceived;
        bill.paidAt = new Date().toISOString();
      }
      return route.fulfill({ json: bill });
    });

    await page.goto('/billing');
    await page.waitForLoadState('networkidle');

    // 1. Verify Pending Requested Order ("Bill Requested") opens full itemized details modal on click
    const pendingCard = page.locator('#pendingOrderCard_42');
    await expect(pendingCard).toBeVisible();
    await pendingCard.click();
    await expect(page.getByText('Order #ORD-042 • Created')).toBeVisible();
    await expect(page.getByText('Extra butter')).toBeVisible();
    await page.locator('button:visible', { hasText: 'close' }).first().click();

    // 2. Open Direct Takeaway Order modal and verify NO immediate payment controls exist
    await page.locator('#openTakeawayModalBtn').click();
    await expect(page.locator('h3', { hasText: 'Direct Takeaway & Parcel Order' })).toBeVisible();
    await expect(page.locator('#placeTakeawayOrderBtn')).toBeVisible();
    await expect(page.locator('button', { hasText: 'Pay Cash' })).toHaveCount(0);
    await expect(page.locator('button', { hasText: 'Pay UPI' })).toHaveCount(0);

    // Add RAJA RANI, enter optional customer name, and place into Need to be Paid
    await page.locator('#takeawayProductGrid button', { hasText: 'Add' }).first().click();
    await page.locator('#takeawayCustomerNameInput').fill('Rahul');
    await page.locator('#placeTakeawayOrderBtn').click();

    // 3. Verify unpaid Takeaway bill appears in Need to be Paid with #BILL-016, #ORD-044, and Rahul
    const takeawayCard = page.locator('#unpaidBillCard_16');
    await expect(takeawayCard).toBeVisible();
    await expect(takeawayCard).toContainText('#ORD-044');
    await expect(takeawayCard).toContainText('Rahul');
    await expect(takeawayCard).toContainText('₹200.00');

    // 4. Open Bill Details modal and click Edit / Add Items to add MATKA DOSA
    await takeawayCard.click();
    await expect(page.getByText('Bill #BILL-016 • #ORD-044')).toBeVisible();
    await page.locator('button', { hasText: 'Edit / Add Items' }).click();

    await expect(page.locator('h3', { hasText: 'Edit Takeaway Order #BILL-016' })).toBeVisible();
    await expect(page.locator('#takeawayCustomerNameInput')).toHaveValue('Rahul');
    await page.locator('#takeawayProductGrid button', { hasText: 'Add' }).nth(1).click();
    await page.locator('#placeTakeawayOrderBtn').click();

    // Updated total should now be ₹500.00
    await expect(takeawayCard).toContainText('₹500.00');

    // 5. Settle payment when ready -> moves to Paid Bills Ledger
    await takeawayCard.locator('button', { hasText: 'Enter Amount & Settle' }).click();
    await page.locator('button', { hasText: 'Pay Cash' }).click();
    await expect(takeawayCard).toHaveCount(0);

    await page.locator('#tabPaidBills').click();
    await expect(page.locator('table')).toContainText('#BILL-016');
    await expect(page.locator('table')).toContainText('Rahul');
  });

  test('Billing tabs and filter toolbar never squash vertically when many unpaid bills overflow on mobile and laptop', async ({ page }) => {
    const manyBills = Array.from({ length: 12 }, (_, idx) => ({
      id: idx + 1,
      orderId: idx + 100,
      diningTableId: idx % 2 === 0 ? null : (idx % 5) + 1,
      tableName: idx % 2 === 0 ? 'Takeaway' : `Table 0${(idx % 5) + 1}`,
      customerName: idx % 2 === 0 ? `Guest ${idx + 1}` : null,
      subtotal: 200,
      tax: 0,
      totalAmount: 200,
      isPaid: false,
      paymentMethod: null,
      amountReceived: null,
      paidAt: null,
      createdAt: new Date().toISOString(),
      items: [
        { id: idx + 1, productId: 101, productName: 'RAJA RANI', categoryName: 'SPECIAL ITEMS', quantity: 1, unitPrice: 200, lineTotal: 200, note: null, isParcel: true }
      ]
    }));

    await page.route('**/api/tables', route => route.fulfill({ json: [] }));
    await page.route('**/api/categories', route => route.fulfill({ json: [] }));
    await page.route('**/api/products', route => route.fulfill({ json: [] }));
    await page.route('**/api/expenses**', route => route.fulfill({ json: [] }));
    await page.route('**/api/orders**', route => route.fulfill({ json: [] }));
    await page.route('**/api/bills**', route => route.fulfill({ json: manyBills }));

    for (const vp of [{ width: 390, height: 844 }, { width: 1024, height: 600 }]) {
      await page.setViewportSize(vp);
      await page.goto('/billing');
      await page.waitForLoadState('networkidle');

      const tabNeedToPay = page.locator('#tabNeedToPay');
      const tabPaidBills = page.locator('#tabPaidBills');
      const tabExpenses = page.locator('#tabExpenses');
      const filterToday = page.locator('#billingFilterToday');

      await expect(tabNeedToPay).toBeVisible();
      await expect(tabPaidBills).toBeVisible();
      await expect(tabExpenses).toBeVisible();
      await expect(filterToday).toBeVisible();

      const needBox = await tabNeedToPay.boundingBox();
      const paidBox = await tabPaidBills.boundingBox();
      const expBox = await tabExpenses.boundingBox();
      const filterBox = await filterToday.boundingBox();

      expect(needBox!.height).toBeGreaterThanOrEqual(30);
      expect(paidBox!.height).toBeGreaterThanOrEqual(30);
      expect(expBox!.height).toBeGreaterThanOrEqual(30);
      expect(filterBox!.height).toBeGreaterThanOrEqual(24);
    }
  });
});
