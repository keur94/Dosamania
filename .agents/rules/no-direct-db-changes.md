---
description: Prohibit direct database changes; always emit a separate SQL file under database/ for manual execution.
---

# No Direct Database Changes

- **Never apply database schema or data changes directly** (local or production). The same database is deployed on production, so every DB change must be run manually by the user.
- Do **not** run `dotnet ef database update`, execute DDL/DML SQL scripts (`CREATE`, `ALTER`, `DROP`, `INSERT`, `UPDATE`, `DELETE`, `TRUNCATE`) against any database, or add automatic migration execution on startup.
- For **every** database change required by a task:
  1. Create a **new, separate `.sql` file** in `database/` for each change, numbered sequentially after the existing scripts (e.g. `03_<short_description>.sql`, `04_<short_description>.sql`).
  2. Make the SQL Server (T-SQL) script safe and **idempotent** (e.g., guard with `IF NOT EXISTS` / `COL_LENGTH(...) IS NULL`).
  3. Do not modify previously applied SQL files; always add a new file.
  4. Share the link to the SQL file(s) with the user so they can execute them on both local and production databases.
