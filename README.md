# Inventory
Set ConnectionStrings__Inventory to a dedicated MySQL 8 database connection. Run dotnet run with .NET 8, then open the displayed local URL. The app creates its tables on first use. Local single-user demo with no authentication. Add, edit and delete an item and refresh to check persistence.
For the automated CRUD check run the local app on http://127.0.0.1:5011 with a disposable database and execute python checks.py.
