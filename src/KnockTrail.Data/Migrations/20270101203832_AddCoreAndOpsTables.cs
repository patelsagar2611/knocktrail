using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KnockTrail.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCoreAndOpsTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ops");

            migrationBuilder.EnsureSchema(
                name: "core");

            migrationBuilder.CreateTable(
                name: "cities",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    region = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cities", x => x.id);
                    table.CheckConstraint("region_is_known", "region in ('north', 'south', 'east', 'west', 'central')");
                });

            migrationBuilder.CreateTable(
                name: "tenants",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_demo = table.Column<bool>(type: "boolean", nullable: false),
                    business_date = table.Column<DateOnly>(type: "date", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenants", x => x.id);
                    table.UniqueConstraint("ak_tenants_id_is_demo", x => new { x.id, x.is_demo });
                });

            migrationBuilder.CreateTable(
                name: "dealers",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    city_id = table.Column<long>(type: "bigint", nullable: false),
                    size_band = table.Column<string>(type: "text", nullable: false),
                    joined_on = table.Column<DateOnly>(type: "date", nullable: false),
                    credit_limit = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    credit_days = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dealers", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("credit_days_not_negative", "credit_days >= 0");
                    table.CheckConstraint("credit_limit_positive", "credit_limit > 0");
                    table.CheckConstraint("size_band_is_known", "size_band in ('small', 'medium', 'large')");
                    table.ForeignKey(
                        name: "fk_dealers_cities_city_id",
                        column: x => x.city_id,
                        principalSchema: "core",
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_dealers_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "demo_slots",
                schema: "core",
                columns: table => new
                {
                    scenario = table.Column<string>(type: "text", nullable: false),
                    current_tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    is_demo = table.Column<bool>(type: "boolean", nullable: false),
                    size = table.Column<string>(type: "text", nullable: false),
                    seed = table.Column<int>(type: "integer", nullable: false),
                    loaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_demo_slots", x => x.scenario);
                    table.CheckConstraint("always_demo", "is_demo");
                    table.CheckConstraint("size_is_known", "size in ('s', 'm', 'l')");
                    table.ForeignKey(
                        name: "demo_slot_needs_demo_company",
                        columns: x => new { x.current_tenant_id, x.is_demo },
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumns: new[] { "id", "is_demo" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "product_categories",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product_categories", x => new { x.tenant_id, x.id });
                    table.ForeignKey(
                        name: "fk_product_categories_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "production_lines",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_production_lines", x => new { x.tenant_id, x.id });
                    table.ForeignKey(
                        name: "fk_production_lines_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "return_reasons",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_return_reasons", x => new { x.tenant_id, x.id });
                    table.ForeignKey(
                        name: "fk_return_reasons_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sales_targets",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    region = table.Column<string>(type: "text", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_sales_targets", x => new { x.tenant_id, x.month, x.region });
                    table.CheckConstraint("amount_not_negative", "amount >= 0");
                    table.CheckConstraint("month_is_first_day", "extract(day from month) = 1");
                    table.CheckConstraint("region_is_known", "region in ('north', 'south', 'east', 'west', 'central')");
                    table.ForeignKey(
                        name: "fk_sales_targets_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "warehouses",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    city_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_warehouses", x => new { x.tenant_id, x.id });
                    table.ForeignKey(
                        name: "fk_warehouses_cities_city_id",
                        column: x => x.city_id,
                        principalSchema: "core",
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_warehouses_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    order_no = table.Column<string>(type: "text", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    ordered_on = table.Column<DateOnly>(type: "date", nullable: false),
                    promised_on = table.Column<DateOnly>(type: "date", nullable: false),
                    cancelled_on = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_orders", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_orders_tenant_id_dealer_id_id", x => new { x.tenant_id, x.dealer_id, x.id });
                    table.CheckConstraint("cancelled_after_ordered", "cancelled_on >= ordered_on");
                    table.CheckConstraint("promised_after_ordered", "promised_on >= ordered_on");
                    table.ForeignKey(
                        name: "fk_orders_dealers_tenant_id_dealer_id",
                        columns: x => new { x.tenant_id, x.dealer_id },
                        principalSchema: "ops",
                        principalTable: "dealers",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_orders_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    paid_on = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_payments_tenant_id_dealer_id_id", x => new { x.tenant_id, x.dealer_id, x.id });
                    table.CheckConstraint("amount_positive", "amount > 0");
                    table.ForeignKey(
                        name: "fk_payments_dealers_tenant_id_dealer_id",
                        columns: x => new { x.tenant_id, x.dealer_id },
                        principalSchema: "ops",
                        principalTable: "dealers",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payments_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "products",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    sku = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_price = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    unit_cost = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    launched_on = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_products", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("dealer_price_positive", "dealer_price > 0");
                    table.CheckConstraint("unit_cost_positive", "unit_cost > 0");
                    table.ForeignKey(
                        name: "fk_products_product_categories_tenant_id_category_id",
                        columns: x => new { x.tenant_id, x.category_id },
                        principalSchema: "ops",
                        principalTable: "product_categories",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_products_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dispatches",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    warehouse_id = table.Column<long>(type: "bigint", nullable: false),
                    dispatched_on = table.Column<DateOnly>(type: "date", nullable: false),
                    delivered_on = table.Column<DateOnly>(type: "date", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dispatches", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_dispatches_tenant_id_dealer_id_id", x => new { x.tenant_id, x.dealer_id, x.id });
                    table.UniqueConstraint("ak_dispatches_tenant_id_order_id_dealer_id_id", x => new { x.tenant_id, x.order_id, x.dealer_id, x.id });
                    table.CheckConstraint("delivered_after_dispatched", "delivered_on >= dispatched_on");
                    table.ForeignKey(
                        name: "dispatch_goes_to_dealer_who_ordered",
                        columns: x => new { x.tenant_id, x.dealer_id, x.order_id },
                        principalSchema: "ops",
                        principalTable: "orders",
                        principalColumns: new[] { "tenant_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_dispatches_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_dispatches_warehouses_tenant_id_warehouse_id",
                        columns: x => new { x.tenant_id, x.warehouse_id },
                        principalSchema: "ops",
                        principalTable: "warehouses",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "batches",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    batch_no = table.Column<string>(type: "text", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    line_id = table.Column<long>(type: "bigint", nullable: false),
                    shift = table.Column<string>(type: "text", nullable: false),
                    started_on = table.Column<DateOnly>(type: "date", nullable: false),
                    finished_on = table.Column<DateOnly>(type: "date", nullable: true),
                    part_lot = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_batches", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_batches_tenant_id_product_id_id", x => new { x.tenant_id, x.product_id, x.id });
                    table.CheckConstraint("finished_after_started", "finished_on >= started_on");
                    table.CheckConstraint("shift_is_known", "shift in ('day', 'night')");
                    table.ForeignKey(
                        name: "fk_batches_production_lines_tenant_id_line_id",
                        columns: x => new { x.tenant_id, x.line_id },
                        principalSchema: "ops",
                        principalTable: "production_lines",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_batches_products_tenant_id_product_id",
                        columns: x => new { x.tenant_id, x.product_id },
                        principalSchema: "ops",
                        principalTable: "products",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_batches_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_lines",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    units = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_order_lines", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_order_lines_tenant_id_order_id_product_id_id", x => new { x.tenant_id, x.order_id, x.product_id, x.id });
                    table.CheckConstraint("unit_price_not_negative", "unit_price >= 0");
                    table.CheckConstraint("units_positive", "units > 0");
                    table.ForeignKey(
                        name: "fk_order_lines_orders_tenant_id_order_id",
                        columns: x => new { x.tenant_id, x.order_id },
                        principalSchema: "ops",
                        principalTable: "orders",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_lines_products_tenant_id_product_id",
                        columns: x => new { x.tenant_id, x.product_id },
                        principalSchema: "ops",
                        principalTable: "products",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_order_lines_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "production_plans",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    plan_date = table.Column<DateOnly>(type: "date", nullable: false),
                    line_id = table.Column<long>(type: "bigint", nullable: false),
                    shift = table.Column<string>(type: "text", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    planned_units = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_production_plans", x => new { x.tenant_id, x.plan_date, x.line_id, x.shift, x.product_id });
                    table.CheckConstraint("planned_units_positive", "planned_units > 0");
                    table.CheckConstraint("shift_is_known", "shift in ('day', 'night')");
                    table.ForeignKey(
                        name: "fk_production_plans_production_lines_tenant_id_line_id",
                        columns: x => new { x.tenant_id, x.line_id },
                        principalSchema: "ops",
                        principalTable: "production_lines",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_production_plans_products_tenant_id_product_id",
                        columns: x => new { x.tenant_id, x.product_id },
                        principalSchema: "ops",
                        principalTable: "products",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_production_plans_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_daily",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    day = table.Column<DateOnly>(type: "date", nullable: false),
                    warehouse_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    closing_units = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stock_daily", x => new { x.tenant_id, x.day, x.warehouse_id, x.product_id });
                    table.CheckConstraint("closing_units_not_negative", "closing_units >= 0");
                    table.ForeignKey(
                        name: "fk_stock_daily_products_tenant_id_product_id",
                        columns: x => new { x.tenant_id, x.product_id },
                        principalSchema: "ops",
                        principalTable: "products",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_daily_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_stock_daily_warehouses_tenant_id_warehouse_id",
                        columns: x => new { x.tenant_id, x.warehouse_id },
                        principalSchema: "ops",
                        principalTable: "warehouses",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoices",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_no = table.Column<string>(type: "text", nullable: false),
                    dispatch_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    invoiced_on = table.Column<DateOnly>(type: "date", nullable: false),
                    due_on = table.Column<DateOnly>(type: "date", nullable: false),
                    taxable_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    gst_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    round_off = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false, computedColumnSql: "taxable_amount + gst_amount + round_off", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoices", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_invoices_tenant_id_dealer_id_id", x => new { x.tenant_id, x.dealer_id, x.id });
                    table.UniqueConstraint("ak_invoices_tenant_id_dispatch_id_id", x => new { x.tenant_id, x.dispatch_id, x.id });
                    table.CheckConstraint("due_after_invoiced", "due_on >= invoiced_on");
                    table.CheckConstraint("gst_amount_not_negative", "gst_amount >= 0");
                    table.CheckConstraint("round_off_under_one_rupee", "round_off > -1 and round_off < 1");
                    table.CheckConstraint("taxable_amount_not_negative", "taxable_amount >= 0");
                    table.ForeignKey(
                        name: "fk_invoices_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "invoice_goes_to_dealer_who_got_goods",
                        columns: x => new { x.tenant_id, x.dealer_id, x.dispatch_id },
                        principalSchema: "ops",
                        principalTable: "dispatches",
                        principalColumns: new[] { "tenant_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inspections",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    batch_id = table.Column<long>(type: "bigint", nullable: false),
                    checked_on = table.Column<DateOnly>(type: "date", nullable: false),
                    sample_units = table.Column<int>(type: "integer", nullable: false),
                    failed_units = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inspections", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("failed_units_within_sample", "failed_units between 0 and sample_units");
                    table.CheckConstraint("sample_units_positive", "sample_units > 0");
                    table.ForeignKey(
                        name: "fk_inspections_batches_tenant_id_batch_id",
                        columns: x => new { x.tenant_id, x.batch_id },
                        principalSchema: "ops",
                        principalTable: "batches",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inspections_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "production_runs",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    batch_id = table.Column<long>(type: "bigint", nullable: false),
                    run_date = table.Column<DateOnly>(type: "date", nullable: false),
                    good_units = table.Column<int>(type: "integer", nullable: false),
                    rejected_units = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_production_runs", x => new { x.tenant_id, x.batch_id, x.run_date });
                    table.CheckConstraint("good_units_not_negative", "good_units >= 0");
                    table.CheckConstraint("rejected_units_not_negative", "rejected_units >= 0");
                    table.ForeignKey(
                        name: "fk_production_runs_batches_tenant_id_batch_id",
                        columns: x => new { x.tenant_id, x.batch_id },
                        principalSchema: "ops",
                        principalTable: "batches",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_production_runs_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dispatch_lines",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    dispatch_id = table.Column<long>(type: "bigint", nullable: false),
                    order_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    order_line_id = table.Column<long>(type: "bigint", nullable: false),
                    product_id = table.Column<long>(type: "bigint", nullable: false),
                    batch_id = table.Column<long>(type: "bigint", nullable: false),
                    units = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dispatch_lines", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_dispatch_lines_tenant_id_batch_id_dealer_id_id", x => new { x.tenant_id, x.batch_id, x.dealer_id, x.id });
                    table.UniqueConstraint("ak_dispatch_lines_tenant_id_dispatch_id_id", x => new { x.tenant_id, x.dispatch_id, x.id });
                    table.CheckConstraint("units_positive", "units > 0");
                    table.ForeignKey(
                        name: "dispatch_line_matches_batch",
                        columns: x => new { x.tenant_id, x.product_id, x.batch_id },
                        principalSchema: "ops",
                        principalTable: "batches",
                        principalColumns: new[] { "tenant_id", "product_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "dispatch_line_matches_dispatch",
                        columns: x => new { x.tenant_id, x.order_id, x.dealer_id, x.dispatch_id },
                        principalSchema: "ops",
                        principalTable: "dispatches",
                        principalColumns: new[] { "tenant_id", "order_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "dispatch_line_matches_order_line",
                        columns: x => new { x.tenant_id, x.order_id, x.product_id, x.order_line_id },
                        principalSchema: "ops",
                        principalTable: "order_lines",
                        principalColumns: new[] { "tenant_id", "order_id", "product_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_dispatch_lines_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_allocations",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    payment_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payment_allocations", x => new { x.tenant_id, x.payment_id, x.invoice_id });
                    table.CheckConstraint("amount_positive", "amount > 0");
                    table.ForeignKey(
                        name: "allocation_matches_invoice",
                        columns: x => new { x.tenant_id, x.dealer_id, x.invoice_id },
                        principalSchema: "ops",
                        principalTable: "invoices",
                        principalColumns: new[] { "tenant_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "allocation_matches_payment",
                        columns: x => new { x.tenant_id, x.dealer_id, x.payment_id },
                        principalSchema: "ops",
                        principalTable: "payments",
                        principalColumns: new[] { "tenant_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_payment_allocations_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "invoice_lines",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    dispatch_line_id = table.Column<long>(type: "bigint", nullable: false),
                    dispatch_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    taxable_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_invoice_lines", x => new { x.tenant_id, x.dispatch_line_id });
                    table.CheckConstraint("taxable_amount_not_negative", "taxable_amount >= 0");
                    table.ForeignKey(
                        name: "fk_invoice_lines_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "invoice_line_matches_dispatch_line",
                        columns: x => new { x.tenant_id, x.dispatch_id, x.dispatch_line_id },
                        principalSchema: "ops",
                        principalTable: "dispatch_lines",
                        principalColumns: new[] { "tenant_id", "dispatch_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "invoice_line_matches_invoice",
                        columns: x => new { x.tenant_id, x.dispatch_id, x.invoice_id },
                        principalSchema: "ops",
                        principalTable: "invoices",
                        principalColumns: new[] { "tenant_id", "dispatch_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "returns",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    dispatch_line_id = table.Column<long>(type: "bigint", nullable: false),
                    batch_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    returned_on = table.Column<DateOnly>(type: "date", nullable: false),
                    units = table.Column<int>(type: "integer", nullable: false),
                    reason_id = table.Column<long>(type: "bigint", nullable: true),
                    settled_on = table.Column<DateOnly>(type: "date", nullable: true),
                    settlement = table.Column<string>(type: "text", nullable: true),
                    replacement_cost = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    freight_cost = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    handling_cost = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_returns", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_returns_tenant_id_dealer_id_id", x => new { x.tenant_id, x.dealer_id, x.id });
                    table.CheckConstraint("freight_cost_not_negative", "freight_cost >= 0");
                    table.CheckConstraint("handling_cost_not_negative", "handling_cost >= 0");
                    table.CheckConstraint("replacement_cost_not_negative", "replacement_cost >= 0");
                    table.CheckConstraint("settled_after_returned", "settled_on >= returned_on");
                    table.CheckConstraint("settled_says_how", "(settled_on is null) = (settlement is null)");
                    table.CheckConstraint("settlement_is_known", "settlement in ('replaced', 'credited', 'rejected')");
                    table.CheckConstraint("units_positive", "units > 0");
                    table.ForeignKey(
                        name: "fk_returns_return_reasons_tenant_id_reason_id",
                        columns: x => new { x.tenant_id, x.reason_id },
                        principalSchema: "ops",
                        principalTable: "return_reasons",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_returns_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "return_matches_dispatch_line",
                        columns: x => new { x.tenant_id, x.batch_id, x.dealer_id, x.dispatch_line_id },
                        principalSchema: "ops",
                        principalTable: "dispatch_lines",
                        principalColumns: new[] { "tenant_id", "batch_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "credit_notes",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    id = table.Column<long>(type: "bigint", nullable: false),
                    return_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    issued_on = table.Column<DateOnly>(type: "date", nullable: false),
                    taxable_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    gst_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    round_off = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false, computedColumnSql: "taxable_amount + gst_amount + round_off", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_notes", x => new { x.tenant_id, x.id });
                    table.UniqueConstraint("ak_credit_notes_tenant_id_dealer_id_id", x => new { x.tenant_id, x.dealer_id, x.id });
                    table.CheckConstraint("gst_amount_not_negative", "gst_amount >= 0");
                    table.CheckConstraint("round_off_under_one_rupee", "round_off > -1 and round_off < 1");
                    table.CheckConstraint("taxable_amount_not_negative", "taxable_amount >= 0");
                    table.ForeignKey(
                        name: "credit_note_matches_return",
                        columns: x => new { x.tenant_id, x.dealer_id, x.return_id },
                        principalSchema: "ops",
                        principalTable: "returns",
                        principalColumns: new[] { "tenant_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_credit_notes_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "credit_note_allocations",
                schema: "ops",
                columns: table => new
                {
                    tenant_id = table.Column<long>(type: "bigint", nullable: false),
                    credit_note_id = table.Column<long>(type: "bigint", nullable: false),
                    invoice_id = table.Column<long>(type: "bigint", nullable: false),
                    dealer_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_credit_note_allocations", x => new { x.tenant_id, x.credit_note_id, x.invoice_id });
                    table.CheckConstraint("amount_positive", "amount > 0");
                    table.ForeignKey(
                        name: "credit_allocation_matches_credit_note",
                        columns: x => new { x.tenant_id, x.dealer_id, x.credit_note_id },
                        principalSchema: "ops",
                        principalTable: "credit_notes",
                        principalColumns: new[] { "tenant_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "credit_allocation_matches_invoice",
                        columns: x => new { x.tenant_id, x.dealer_id, x.invoice_id },
                        principalSchema: "ops",
                        principalTable: "invoices",
                        principalColumns: new[] { "tenant_id", "dealer_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_credit_note_allocations_tenants_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "core",
                        principalTable: "tenants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_batches_tenant_id_batch_no",
                schema: "ops",
                table: "batches",
                columns: new[] { "tenant_id", "batch_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_batches_tenant_id_finished_on",
                schema: "ops",
                table: "batches",
                columns: new[] { "tenant_id", "finished_on" });

            migrationBuilder.CreateIndex(
                name: "ix_cities_name_state",
                schema: "core",
                table: "cities",
                columns: new[] { "name", "state" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_credit_note_allocations_tenant_id_invoice_id",
                schema: "ops",
                table: "credit_note_allocations",
                columns: new[] { "tenant_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_tenant_id_issued_on",
                schema: "ops",
                table: "credit_notes",
                columns: new[] { "tenant_id", "issued_on" });

            migrationBuilder.CreateIndex(
                name: "ix_credit_notes_tenant_id_return_id",
                schema: "ops",
                table: "credit_notes",
                columns: new[] { "tenant_id", "return_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_dealers_tenant_id_code",
                schema: "ops",
                table: "dealers",
                columns: new[] { "tenant_id", "code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_demo_slots_current_tenant_id",
                schema: "core",
                table: "demo_slots",
                column: "current_tenant_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_dispatch_lines_tenant_id_order_line_id",
                schema: "ops",
                table: "dispatch_lines",
                columns: new[] { "tenant_id", "order_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_dispatches_tenant_id_dispatched_on",
                schema: "ops",
                table: "dispatches",
                columns: new[] { "tenant_id", "dispatched_on" });

            migrationBuilder.CreateIndex(
                name: "ix_inspections_tenant_id_batch_id",
                schema: "ops",
                table: "inspections",
                columns: new[] { "tenant_id", "batch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoice_lines_tenant_id_invoice_id",
                schema: "ops",
                table: "invoice_lines",
                columns: new[] { "tenant_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_invoices_tenant_id_invoice_no",
                schema: "ops",
                table: "invoices",
                columns: new[] { "tenant_id", "invoice_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_invoices_tenant_id_invoiced_on",
                schema: "ops",
                table: "invoices",
                columns: new[] { "tenant_id", "invoiced_on" });

            migrationBuilder.CreateIndex(
                name: "ix_orders_tenant_id_order_no",
                schema: "ops",
                table: "orders",
                columns: new[] { "tenant_id", "order_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_orders_tenant_id_ordered_on",
                schema: "ops",
                table: "orders",
                columns: new[] { "tenant_id", "ordered_on" });

            migrationBuilder.CreateIndex(
                name: "ix_payment_allocations_tenant_id_invoice_id",
                schema: "ops",
                table: "payment_allocations",
                columns: new[] { "tenant_id", "invoice_id" });

            migrationBuilder.CreateIndex(
                name: "ix_payments_tenant_id_paid_on",
                schema: "ops",
                table: "payments",
                columns: new[] { "tenant_id", "paid_on" });

            migrationBuilder.CreateIndex(
                name: "ix_product_categories_tenant_id_name",
                schema: "ops",
                table: "product_categories",
                columns: new[] { "tenant_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_production_lines_tenant_id_name",
                schema: "ops",
                table: "production_lines",
                columns: new[] { "tenant_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_production_runs_tenant_id_run_date",
                schema: "ops",
                table: "production_runs",
                columns: new[] { "tenant_id", "run_date" });

            migrationBuilder.CreateIndex(
                name: "ix_products_tenant_id_sku",
                schema: "ops",
                table: "products",
                columns: new[] { "tenant_id", "sku" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_return_reasons_tenant_id_name",
                schema: "ops",
                table: "return_reasons",
                columns: new[] { "tenant_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_returns_tenant_id_batch_id",
                schema: "ops",
                table: "returns",
                columns: new[] { "tenant_id", "batch_id" });

            migrationBuilder.CreateIndex(
                name: "ix_returns_tenant_id_dispatch_line_id",
                schema: "ops",
                table: "returns",
                columns: new[] { "tenant_id", "dispatch_line_id" });

            migrationBuilder.CreateIndex(
                name: "ix_returns_tenant_id_returned_on",
                schema: "ops",
                table: "returns",
                columns: new[] { "tenant_id", "returned_on" });

            migrationBuilder.CreateIndex(
                name: "ix_warehouses_tenant_id_name",
                schema: "ops",
                table: "warehouses",
                columns: new[] { "tenant_id", "name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "credit_note_allocations",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "demo_slots",
                schema: "core");

            migrationBuilder.DropTable(
                name: "inspections",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "invoice_lines",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "payment_allocations",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "production_plans",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "production_runs",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "sales_targets",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "stock_daily",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "credit_notes",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "invoices",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "payments",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "returns",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "return_reasons",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "dispatch_lines",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "batches",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "dispatches",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "order_lines",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "production_lines",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "warehouses",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "orders",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "products",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "dealers",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "product_categories",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "cities",
                schema: "core");

            migrationBuilder.DropTable(
                name: "tenants",
                schema: "core");
        }
    }
}
