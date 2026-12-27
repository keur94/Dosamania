# Repository Guidelines for Agents

## Strict Rule: No Direct Database Changes

- **Never apply database schema or data changes directly.** Because the same database structure is deployed in production, all DB changes must be reviewed and executed manually by the user across environments.
- **Forbidden actions (do not run automatically):**
  - `dotnet ef database update` or any automated migration execution against a database.
  - Executing `CREATE`, `ALTER`, `DROP`, `INSERT`, `UPDATE`, `DELETE`, `TRUNCATE`, or seed scripts directly against SQL Server (local or production).
  - Adding automatic runtime migration / schema mutation code on app startup (e.g., `Database.Migrate()`).
- **Required workflow for every DB change:**
  1. Create a **separate SQL file** inside [`database/`](database/) for each individual database change — never combine unrelated changes into an older script.
  2. Follow the sequential naming convention matching existing files (`01_init_database.sql`, `02_seed_menu.sql`, so use `03_<short_description>.sql`, `04_<short_description>.sql`, etc.).
  3. Write safe, **idempotent** SQL Server (T-SQL) statements (e.g., check `IF NOT EXISTS` / `COL_LENGTH(...) IS NULL` before altering schema or inserting seed data).
  4. In your final response, link to the newly created `.sql` file(s) and clearly tell the user to review and run them manually on both local and production databases.
