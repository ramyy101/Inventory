# Inventory
Set INVENTORY_PASSWORD to a unique random secret (16–128 characters) outside source control. Set ConnectionStrings__Inventory to a dedicated MySQL 8 database connection. Run dotnet run with .NET 8, then open the displayed local URL. The app creates its tables on first use. Sign in with the operator password. Add, edit and delete an item and refresh to check persistence.
For the automated CRUD check run the local app on http://127.0.0.1:5011 with a disposable database and execute python checks.py.

## Preview

Sample inventory, reorder suggestions, receiving and movement history.

<img src="docs/media/01-Overview.png" width="860" alt="Overview">

[Watch the demo](docs/media/Inventory.mp4) · [Reorder](docs/media/02-Reorder.png) · [Receive](docs/media/03-Receive.png) · [History](docs/media/04-History.png)

## Stock control

For an existing v1 database, back up the database and run upgrade.sql exactly once before launching the update. Skip this script on a new database. Keep this single-user app on localhost.

Unit costs are in EGP and stored as integer piastres. The reorder list includes items at or below minimum and suggests buying enough to reach twice the minimum, with at least one unit suggested. Record the quantity and supplier reference when a delivery arrives. Choose Issue stock to record a dispatch. The history tab shows the latest 200 records.

## Operator access

The dashboard uses one operator account. The session cookie expires after 30 minutes and the login endpoint permits eight attempts per minute per server. Keep the service on localhost. HTTP is restricted to loopback. Run checks.py with the same environment and a disposable database. API clients must POST a JSON password to /session, retain the cookie and send X-Stockroom with value 1 for all writes including sign-in. Include the last read version when editing a product.
