Enterprise POS System - Final Project

HOW TO RUN:
1. Open SSMS (SQL Server Management Studio).
2. Run the attached "PosDB_Script.sql" file to create the database and tables.
3. Open the "JamAlPOS.sln" file in Visual Studio 2019/2022.
4. Check "App.config". Ensure the connection string matches your SQL Server instance.
   (Currently set to: Server=(localdb)\MSSQLLocalDB;Database=PosDB;Integrated Security=True;)
5. Build and Run the project.

DEFAULT LOGINS:
Admin:
  Username: admin
  Password: Admin@123

Manager:
  Username: manager
  Password: Manager@123

Cashier:
  Username: cashier
  Password: Cashier@123

ARCHITECTURE NOTES:
- UI is built with modern WinForms (custom theme, zero external libraries).
- Checkout and Inventory use ADO.NET Stored Procedures for ACID compliance and stock locking.
- Catalog and Product reading/writing uses LINQ to SQL (Code-First Attribute Mapping, as the VS O/R Designer has a known HRESULT E_FAIL bug on my machine).