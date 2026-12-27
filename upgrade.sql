-- Existing v1 MySQL 8 databases only. Back up first. Run once before starting v2.
ALTER TABLE Items ADD Sku varchar(32), ADD Version int NOT NULL DEFAULT 0,
 ADD ReorderPoint int NOT NULL DEFAULT 0, ADD CostCents int NOT NULL DEFAULT 0;
UPDATE Items SET Sku=CONCAT('SKU-',Id);
ALTER TABLE Items MODIFY Sku varchar(32) NOT NULL, ADD UNIQUE INDEX IX_Items_Sku(Sku);
CREATE TABLE Movements (Id int PRIMARY KEY AUTO_INCREMENT, Sku longtext NOT NULL,
 Name longtext NOT NULL, Delta int NOT NULL, Balance int NOT NULL, Reason longtext NOT NULL, CreatedAt datetime(6) NOT NULL);
INSERT INTO Movements(Sku, Name, Delta, Balance, Reason, CreatedAt)
 SELECT Sku,Name,Quantity,Quantity,'Opening balance',UTC_TIMESTAMP() FROM Items;
