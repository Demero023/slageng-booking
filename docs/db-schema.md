# Database Schema

Hosted on **Supabase (PostgreSQL)**.

## `tables`

VIP tables available for booking.

| Column       | Type                    | Notes                             |
| ------------ | ----------------------- | --------------------------------- |
| `id`         | `bigint` (PK, identity) | Auto-increment                    |
| `name`       | `text`                  | e.g. "VIP 1"                      |
| `capacity`   | `integer`               | Must be > 0 (DB check constraint) |
| `zone`       | `text`                  | Defaults to "Main floor"          |
| `created_at` | `timestamptz`           | Defaults to now()                 |

## `bookings`

One row per confirmed booking.

| Column         | Type                      | Notes                 |
| -------------- | ------------------------- | --------------------- |
| `id`           | `uuid` (PK)               | Unguessable public ID |
| `table_id`     | `bigint` (FK → tables.id) | Cascade delete        |
| `name`         | `text`                    | Customer name         |
| `phone`        | `text`                    | Customer phone        |
| `booking_date` | `date`                    | Night of the booking  |
| `created_at`   | `timestamptz`             | Defaults to now()     |

## Critical constraint

```sql
constraint unique_table_per_date unique (table_id, booking_date)
```
