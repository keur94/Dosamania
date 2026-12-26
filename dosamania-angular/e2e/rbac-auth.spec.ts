import { test, expect } from '@playwright/test';

test.describe('RBAC & JWT Authentication Workflow', () => {

  test.beforeAll(async ({ request }) => {
    // Reset test users if they exist so the test suite is completely idempotent
    try {
      const loginRes = await request.post('http://localhost:5000/api/auth/login', {
        data: { username: 'Krips@Dosamania', password: '9925133638' }
      });
      if (loginRes.ok()) {
        const { token } = await loginRes.json();
        const usersRes = await request.get('http://localhost:5000/api/users', {
          headers: { Authorization: `Bearer ${token}` }
        });
        if (usersRes.ok()) {
          const users = await usersRes.json();
          for (const u of users) {
            if (['captain1', 'cashier1'].includes(u.username)) {
              await request.delete(`http://localhost:5000/api/users/${u.id}`, {
                headers: { Authorization: `Bearer ${token}` }
              });
            }
          }
        }
      }
    } catch {
      // Ignore if backend wasn't ready
    }
  });

  test('Test 1: Unauthenticated user visiting /dashboard is redirected to /login', async ({ page }) => {
    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());

    // Attempt direct navigation to dashboard
    await page.goto('http://localhost:4200/dashboard');
    await page.waitForURL('**/login');

    // Verify login form is displayed
    await expect(page.locator('#usernameInput')).toBeVisible();
    await expect(page.locator('#passwordInput')).toBeVisible();
    await expect(page.locator('#loginSubmitBtn')).toBeVisible();
    await expect(page.locator('#loginSubmitBtn')).toContainText('Login');
    await expect(page.locator('text=Secured with Role-Based Access Control')).not.toBeVisible();
  });

  test('Test 2: Login with Krips@Dosamania / 9925133638 succeeds and opens SuperAdmin view with /users accessible', async ({ page }) => {
    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());
    await page.reload();

    await page.locator('#usernameInput').fill('Krips@Dosamania');
    await page.locator('#passwordInput').fill('9925133638');
    await page.locator('#loginSubmitBtn').click();

    // SuperAdmin lands on dashboard
    await page.waitForURL('**/dashboard');
    await expect(page.locator('#sidebarUsername')).toHaveText('Krips@Dosamania');
    await expect(page.locator('#sidebarUserRole')).toHaveText('SuperAdmin');

    // Verify /users link is visible in desktop sidebar
    const usersLink = page.locator('aside a[routerLink="/users"]');
    await expect(usersLink).toBeVisible();

    // Navigate to /users
    await usersLink.click();
    await page.waitForURL('**/users');
    await expect(page.locator('h1:has-text("User Management")')).toBeVisible();
  });

  test('Test 3: SuperAdmin creates Captain user (captain1 / cap123) and Cashier user (cashier1 / cash123)', async ({ page }) => {
    // Log in as SuperAdmin
    await page.goto('http://localhost:4200/login');
    await page.locator('#usernameInput').fill('Krips@Dosamania');
    await page.locator('#passwordInput').fill('9925133638');
    await page.locator('#loginSubmitBtn').click();
    await page.waitForURL('**/dashboard');

    await page.goto('http://localhost:4200/users');
    await page.waitForURL('**/users');

    // 1. Create Captain user
    await page.locator('#addUserBtn').click();
    await expect(page.locator('#addUserModal')).toBeVisible();

    await page.locator('#newUsernameInput').fill('captain1');
    await page.locator('#newPasswordInput').fill('cap123');
    await page.locator('#newRoleSelect').selectOption('Captain');
    await page.locator('#submitAddUserBtn').click();

    await expect(page.locator('#userSuccessMessage')).toBeVisible({ timeout: 10000 });
    await expect(page.locator('.divide-y').getByText('captain1', { exact: true })).toBeVisible();

    // 2. Create Cashier user
    await page.locator('#addUserBtn').click();
    await expect(page.locator('#addUserModal')).toBeVisible();

    await page.locator('#newUsernameInput').fill('cashier1');
    await page.locator('#newPasswordInput').fill('cash123');
    await page.locator('#newRoleSelect').selectOption('Cashier');
    await page.locator('#submitAddUserBtn').click();

    await expect(page.locator('#userSuccessMessage')).toBeVisible({ timeout: 10000 });
    await expect(page.locator('.divide-y').getByText('cashier1', { exact: true })).toBeVisible();
  });

  test('Test 4: Login as Captain -> only Floor Plan (/tables) and POS (/pos) are accessible; navigating to /billing or /users redirects away', async ({ page }) => {
    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());
    await page.reload();

    await page.locator('#usernameInput').fill('captain1');
    await page.locator('#passwordInput').fill('cap123');
    await page.locator('#loginSubmitBtn').click();

    // Captain lands directly on /tables (Floor Plan)
    await page.waitForURL('**/tables');
    await expect(page.locator('#sidebarUsername')).toHaveText('captain1');
    await expect(page.locator('#sidebarUserRole')).toHaveText('Captain');

    // Check visible links
    await expect(page.locator('aside a[routerLink="/tables"]')).toBeVisible();
    await expect(page.locator('aside a[routerLink="/pos"]')).toBeVisible();
    await expect(page.locator('aside a[routerLink="/billing"]')).not.toBeVisible();
    await expect(page.locator('aside a[routerLink="/menu"]')).not.toBeVisible();
    await expect(page.locator('aside a[routerLink="/users"]')).not.toBeVisible();

    // Attempt unauthorized navigation to /billing
    await page.goto('http://localhost:4200/billing');
    // Guard redirects back to Captain's default page /tables
    await page.waitForURL('**/tables');
    await expect(page).toHaveURL(/.*\/tables/);

    // Attempt unauthorized navigation to /users
    await page.goto('http://localhost:4200/users');
    await page.waitForURL('**/tables');
    await expect(page).toHaveURL(/.*\/tables/);
  });

  test('Test 5: Login as Cashier -> only POS (/pos) and Billing (/billing) are accessible', async ({ page }) => {
    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());
    await page.reload();

    await page.locator('#usernameInput').fill('cashier1');
    await page.locator('#passwordInput').fill('cash123');
    await page.locator('#loginSubmitBtn').click();

    // Cashier lands directly on /pos (POS Terminal)
    await page.waitForURL('**/pos');
    await expect(page.locator('#sidebarUsername')).toHaveText('cashier1');
    await expect(page.locator('#sidebarUserRole')).toHaveText('Cashier');

    // Check visible links
    await expect(page.locator('aside a[routerLink="/pos"]')).toBeVisible();
    await expect(page.locator('aside a[routerLink="/billing"]')).toBeVisible();
    await expect(page.locator('aside a[routerLink="/tables"]')).not.toBeVisible();
    await expect(page.locator('aside a[routerLink="/users"]')).not.toBeVisible();

    // Attempt unauthorized navigation to /tables
    await page.goto('http://localhost:4200/tables');
    // Guard redirects back to Cashier's default page /pos
    await page.waitForURL('**/pos');
    await expect(page).toHaveURL(/.*\/pos/);

    // Attempt unauthorized navigation to /users
    await page.goto('http://localhost:4200/users');
    await page.waitForURL('**/pos');
    await expect(page).toHaveURL(/.*\/pos/);
  });

  test('Test 6: Multi-tab sync: New browser tab is automatically logged in', async ({ context, page }) => {
    // 1. Log in as cashier1 in tab 1
    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());
    await page.reload();

    await page.locator('#usernameInput').fill('cashier1');
    await page.locator('#passwordInput').fill('cash123');
    await page.locator('#loginSubmitBtn').click();
    await page.waitForURL('**/pos');

    // 2. Open new tab in same browser context (sharing localStorage)
    const newPage = await context.newPage();
    await newPage.goto('http://localhost:4200/billing');

    // It should load /billing without redirecting to /login
    await newPage.waitForURL('**/billing');
    await expect(newPage.locator('#sidebarUsername')).toHaveText('cashier1');

    await newPage.close();
  });

  test('Test 7: Logout clears session and redirects to /login', async ({ page }) => {
    // 1. Log in as cashier1
    await page.goto('http://localhost:4200/login');
    await page.locator('#usernameInput').fill('cashier1');
    await page.locator('#passwordInput').fill('cash123');
    await page.locator('#loginSubmitBtn').click();
    await page.waitForURL('**/pos');

    // 2. Click logout in sidebar
    await page.locator('#sidebarLogoutBtn').click();
    await page.waitForURL('**/login');

    // 3. Verify token is cleared from localStorage
    const token = await page.evaluate(() => localStorage.getItem('dosamania_auth_token'));
    expect(token).toBeNull();

    // 4. Attempting to visit /dashboard now redirects back to /login
    await page.goto('http://localhost:4200/dashboard');
    await page.waitForURL('**/login');
    await expect(page.locator('#usernameInput')).toBeVisible();
  });

  test('Test 8: Invalid credentials display error message and keep user on /login', async ({ page }) => {
    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());
    await page.reload();

    await page.locator('#usernameInput').fill('Krips@Dosamania');
    await page.locator('#passwordInput').fill('wrong-password');
    await page.locator('#loginSubmitBtn').click();

    await expect(page.locator('#loginErrorMessage')).toBeVisible({ timeout: 5000 });
    await expect(page).toHaveURL(/.*\/login/);
  });

  test('Test 9: Expired JWT token in localStorage auto-logs out and redirects to /login', async ({ page }) => {
    // Create a fake expired JWT (exp in the past: 2020-01-01)
    const header = Buffer.from(JSON.stringify({ alg: 'HS256', typ: 'JWT' })).toString('base64url');
    const payload = Buffer.from(JSON.stringify({ sub: '1', name: 'Krips@Dosamania', role: 'SuperAdmin', exp: 1577836800 })).toString('base64url');
    const expiredJwt = `${header}.${payload}.fakesig`;

    await page.goto('http://localhost:4200/login');
    await page.evaluate((t) => {
      localStorage.setItem('dosamania_auth_token', t);
      localStorage.setItem('dosamania_auth_user', JSON.stringify({ id: 1, username: 'Krips@Dosamania', role: 'SuperAdmin' }));
    }, expiredJwt);

    // Reloading or visiting /dashboard with expired token must auto-clear and land on /login
    await page.goto('http://localhost:4200/dashboard');
    await page.waitForURL('**/login');

    const storedToken = await page.evaluate(() => localStorage.getItem('dosamania_auth_token'));
    expect(storedToken).toBeNull();

    // And logging in fresh works cleanly
    await page.locator('#usernameInput').fill('Krips@Dosamania');
    await page.locator('#passwordInput').fill('9925133638');
    await page.locator('#loginSubmitBtn').click();
    await page.waitForURL('**/dashboard');
  });

  test('Test 10: Mobile viewport (OnePlus 12R) SuperAdmin login and full app navigation smoke test', async ({ page }) => {
    await page.setViewportSize({ width: 412, height: 915 });
    const errors: string[] = [];
    page.on('pageerror', err => errors.push(err.message));

    await page.goto('http://localhost:4200/login');
    await page.evaluate(() => localStorage.clear());
    await page.reload();

    await page.locator('#usernameInput').fill('Krips@Dosamania');
    await page.locator('#passwordInput').fill('9925133638');
    await page.locator('#loginSubmitBtn').click();

    await page.waitForURL('**/dashboard');
    await expect(page.locator('#mobileBottomNav a[routerLink="/users"]')).toBeVisible();

    for (const route of ['/tables', '/pos', '/billing', '/menu', '/summary', '/users']) {
      await page.goto(`http://localhost:4200${route}`);
      await page.waitForURL(`**${route}`);
      await page.waitForTimeout(300);
    }

    expect(errors).toEqual([]);
  });

});
