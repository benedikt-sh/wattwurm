CREATE TABLE devices (
	"Id" integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
	"MacAddress" text NOT NULL UNIQUE CHECK ("MacAddress" ~ '^[0-9A-F]{12}$'),
	"Status" text NOT NULL DEFAULT 'new' CHECK ("Status" IN ('new', 'added', 'ignored')),
	"Model" text NOT NULL,
	-- Not every device has its own address, for example sensors behind a gateway
	"IpAddress" text,
	"NeedsPassword" boolean NOT NULL,
	"Name" text,
	"Icon" text,
	"Number" integer CHECK ("Number" BETWEEN 0 AND 99),
	"EncryptedPassword" bytea,
	"CreatedAt" timestamptz NOT NULL DEFAULT now(),
	CHECK ("Status" <> 'added' OR ("Name" IS NOT NULL AND "Icon" IS NOT NULL))
);
