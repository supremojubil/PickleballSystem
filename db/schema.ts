import {
  boolean,
  index,
  integer,
  numeric,
  pgTable,
  text,
  timestamp,
  unique,
  uuid,
  varchar,
} from "drizzle-orm/pg-core";

/*
 * ============================================================
 * ORGANIZATIONS
 * ============================================================
 *
 * Top-level tenant.
 *
 * One organization represents one business/company using
 * the Pickleball Management System.
 */
export const organizations = pgTable(
  "organizations",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    name: varchar("name", { length: 150 }).notNull(),

    slug: varchar("slug", { length: 100 }).notNull(),

    email: varchar("email", { length: 255 }),

    phone: varchar("phone", { length: 50 }),

    address: text("address"),

    timezone: varchar("timezone", { length: 100 })
      .notNull()
      .default("Asia/Manila"),

    currency: varchar("currency", { length: 3 })
      .notNull()
      .default("PHP"),

    isActive: boolean("is_active")
      .notNull()
      .default(true),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    unique("organizations_slug_unique").on(table.slug),
    index("organizations_name_idx").on(table.name),
  ]
);


/*
 * ============================================================
 * BRANCHES
 * ============================================================
 *
 * An organization can have multiple branches/facilities.
 */
export const branches = pgTable(
  "branches",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    organizationId: uuid("organization_id")
      .notNull()
      .references(() => organizations.id, {
        onDelete: "cascade",
      }),

    name: varchar("name", { length: 150 }).notNull(),

    code: varchar("code", { length: 50 }).notNull(),

    address: text("address"),

    phone: varchar("phone", { length: 50 }),

    email: varchar("email", { length: 255 }),

    timezone: varchar("timezone", { length: 100 })
      .notNull()
      .default("Asia/Manila"),

    isActive: boolean("is_active")
      .notNull()
      .default(true),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    unique("branches_organization_code_unique").on(
      table.organizationId,
      table.code
    ),

    index("branches_organization_id_idx").on(
      table.organizationId
    ),

    index("branches_name_idx").on(table.name),
  ]
);


/*
 * ============================================================
 * USERS
 * ============================================================
 *
 * System users/staff.
 *
 * Authentication will be implemented later using Auth.js.
 * This table is intentionally kept independent from the
 * authentication implementation.
 */
export const users = pgTable(
  "users",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    organizationId: uuid("organization_id")
      .notNull()
      .references(() => organizations.id, {
        onDelete: "cascade",
      }),

    branchId: uuid("branch_id").references(() => branches.id, {
      onDelete: "set null",
    }),

    name: varchar("name", { length: 150 }).notNull(),

    email: varchar("email", { length: 255 }).notNull(),

    phone: varchar("phone", { length: 50 }),

    role: varchar("role", { length: 50 })
      .notNull()
      .default("staff"),

    isActive: boolean("is_active")
      .notNull()
      .default(true),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    unique("users_organization_email_unique").on(
      table.organizationId,
      table.email
    ),

    index("users_organization_id_idx").on(
      table.organizationId
    ),

    index("users_branch_id_idx").on(table.branchId),

    index("users_email_idx").on(table.email),
  ]
);


/*
 * ============================================================
 * CUSTOMERS
 * ============================================================
 *
 * Customers/players who make bookings.
 *
 * A customer belongs to an organization so the same customer
 * information is isolated between SaaS tenants.
 */
export const customers = pgTable(
  "customers",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    organizationId: uuid("organization_id")
      .notNull()
      .references(() => organizations.id, {
        onDelete: "cascade",
      }),

    firstName: varchar("first_name", { length: 100 }).notNull(),

    lastName: varchar("last_name", { length: 100 }).notNull(),

    email: varchar("email", { length: 255 }),

    phone: varchar("phone", { length: 50 }).notNull(),

    address: text("address"),

    notes: text("notes"),

    isActive: boolean("is_active")
      .notNull()
      .default(true),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    index("customers_organization_id_idx").on(
      table.organizationId
    ),

    index("customers_phone_idx").on(table.phone),

    index("customers_name_idx").on(
      table.lastName,
      table.firstName
    ),
  ]
);


/*
 * ============================================================
 * COURTS
 * ============================================================
 *
 * Physical pickleball courts inside a branch.
 */
export const courts = pgTable(
  "courts",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    branchId: uuid("branch_id")
      .notNull()
      .references(() => branches.id, {
        onDelete: "cascade",
      }),

    name: varchar("name", { length: 100 }).notNull(),

    code: varchar("code", { length: 50 }).notNull(),

    description: text("description"),

    isActive: boolean("is_active")
      .notNull()
      .default(true),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    unique("courts_branch_code_unique").on(
      table.branchId,
      table.code
    ),

    index("courts_branch_id_idx").on(table.branchId),

    index("courts_name_idx").on(table.name),
  ]
);


/*
 * ============================================================
 * COURT RATES
 * ============================================================
 *
 * Pricing rules for courts.
 *
 * Examples:
 *
 * Regular Weekday
 * Weekend
 * Peak Hour
 * Off-Peak
 * Holiday
 * Member Rate
 * Non-Member Rate
 *
 * We will make the rate engine more sophisticated later.
 */
export const courtRates = pgTable(
  "court_rates",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    courtId: uuid("court_id")
      .notNull()
      .references(() => courts.id, {
        onDelete: "cascade",
      }),

    name: varchar("name", { length: 100 }).notNull(),

    description: text("description"),

    rateType: varchar("rate_type", { length: 50 })
      .notNull()
      .default("regular"),

    price: numeric("price", {
      precision: 12,
      scale: 2,
    }).notNull(),

    durationMinutes: integer("duration_minutes")
      .notNull()
      .default(60),

    startTime: varchar("start_time", {
      length: 5,
    }),

    endTime: varchar("end_time", {
      length: 5,
    }),

    dayOfWeek: integer("day_of_week"),

    isActive: boolean("is_active")
      .notNull()
      .default(true),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    index("court_rates_court_id_idx").on(table.courtId),

    index("court_rates_active_idx").on(
      table.isActive
    ),
  ]
);


/*
 * ============================================================
 * BOOKINGS
 * ============================================================
 *
 * A booking reserves a court for a customer.
 *
 * Important:
 * The database/application layer will later enforce
 * overlapping-booking protection.
 */
export const bookings = pgTable(
  "bookings",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    organizationId: uuid("organization_id")
      .notNull()
      .references(() => organizations.id, {
        onDelete: "cascade",
      }),

    branchId: uuid("branch_id")
      .notNull()
      .references(() => branches.id, {
        onDelete: "restrict",
      }),

    courtId: uuid("court_id")
      .notNull()
      .references(() => courts.id, {
        onDelete: "restrict",
      }),

    customerId: uuid("customer_id")
      .notNull()
      .references(() => customers.id, {
        onDelete: "restrict",
      }),

    bookingNumber: varchar("booking_number", {
      length: 50,
    }).notNull(),

    startAt: timestamp("start_at", {
      withTimezone: true,
    }).notNull(),

    endAt: timestamp("end_at", {
      withTimezone: true,
    }).notNull(),

    status: varchar("status", { length: 30 })
      .notNull()
      .default("pending"),

    rate: numeric("rate", {
      precision: 12,
      scale: 2,
    }).notNull(),

    totalAmount: numeric("total_amount", {
      precision: 12,
      scale: 2,
    }).notNull(),

    notes: text("notes"),

    createdBy: uuid("created_by").references(
      () => users.id,
      {
        onDelete: "set null",
      }
    ),

    checkedInAt: timestamp("checked_in_at", {
      withTimezone: true,
    }),

    completedAt: timestamp("completed_at", {
      withTimezone: true,
    }),

    cancelledAt: timestamp("cancelled_at", {
      withTimezone: true,
    }),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    unique("bookings_organization_number_unique").on(
      table.organizationId,
      table.bookingNumber
    ),

    index("bookings_organization_id_idx").on(
      table.organizationId
    ),

    index("bookings_branch_id_idx").on(
      table.branchId
    ),

    index("bookings_court_id_idx").on(
      table.courtId
    ),

    index("bookings_customer_id_idx").on(
      table.customerId
    ),

    index("bookings_start_at_idx").on(
      table.startAt
    ),

    index("bookings_status_idx").on(
      table.status
    ),
  ]
);


/*
 * ============================================================
 * PAYMENTS
 * ============================================================
 *
 * Basic payment recording for bookings.
 *
 * Online payment gateway integration will be added later.
 */
export const payments = pgTable(
  "payments",
  {
    id: uuid("id").defaultRandom().primaryKey(),

    organizationId: uuid("organization_id")
      .notNull()
      .references(() => organizations.id, {
        onDelete: "cascade",
      }),

    bookingId: uuid("booking_id")
      .notNull()
      .references(() => bookings.id, {
        onDelete: "restrict",
      }),

    amount: numeric("amount", {
      precision: 12,
      scale: 2,
    }).notNull(),

    paymentMethod: varchar("payment_method", {
      length: 30,
    }).notNull(),

    status: varchar("status", {
      length: 30,
    })
      .notNull()
      .default("paid"),

    referenceNumber: varchar("reference_number", {
      length: 100,
    }),

    paidAt: timestamp("paid_at", {
      withTimezone: true,
    }),

    notes: text("notes"),

    createdBy: uuid("created_by").references(
      () => users.id,
      {
        onDelete: "set null",
      }
    ),

    createdAt: timestamp("created_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),

    updatedAt: timestamp("updated_at", {
      withTimezone: true,
    })
      .notNull()
      .defaultNow(),
  },
  (table) => [
    index("payments_organization_id_idx").on(
      table.organizationId
    ),

    index("payments_booking_id_idx").on(
      table.bookingId
    ),

    index("payments_status_idx").on(
      table.status
    ),

    index("payments_reference_number_idx").on(
      table.referenceNumber
    ),
  ]
);