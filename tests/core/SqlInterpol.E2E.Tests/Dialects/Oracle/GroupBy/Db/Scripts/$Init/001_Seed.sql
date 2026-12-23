CREATE USER "dbo" IDENTIFIED BY "Password123!" QUOTA UNLIMITED ON USERS;

CREATE TABLE "dbo"."Orders" (
    "Id" NUMBER(10) PRIMARY KEY,
    "CustomerId" NUMBER(10) NOT NULL,
    "order_status" VARCHAR2(50) NOT NULL,
    "Total" NUMBER(10, 2) NOT NULL,
    "CategoryId" NUMBER(10) NOT NULL,
    "created_at" TIMESTAMP NOT NULL
);

INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (1, 100, 'Pending', 50.00, 10, TIMESTAMP '2025-01-01 10:00:00');
INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (2, 101, 'Pending', 75.00, 10, TIMESTAMP '2025-01-02 10:00:00');
INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (3, 102, 'Shipped', 120.00, 20, TIMESTAMP '2025-01-03 10:00:00');
INSERT INTO "dbo"."Orders" ("Id", "CustomerId", "order_status", "Total", "CategoryId", "created_at") VALUES (4, 103, 'Shipped', 80.00, 10, TIMESTAMP '2025-01-04 10:00:00');
