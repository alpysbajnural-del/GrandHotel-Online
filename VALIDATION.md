# V8 source validation

- C# lexical / brace sanity: 28 files
- Required assets and controllers exist
- JavaScript syntax: node --check passed both scripts
- Render blueprint YAML parse and key settings passed
- JSON appsettings parses
- Room-night PK and transactional booking/reschedule source checks passed
- SQLite unique room/night constraint rejects same-night double booking
- Checkout-date next-day book allowed in SQLite uniqueness test
- App_Data secrets excluded from output

.NET компиляциясы, PostgreSQL іске қосу, нақты браузер тесттері бұл ортада **орындалмады**. Статикалық тесттер толық жұмысқа кепілдік бермейді.

## V9 change checks
- JavaScript syntax: `node --check` passed for site.js and language.js.
- C# lexical/brace checks passed for ServiceCatalog and modified service controllers; not a compilation test.
- View source checks: location/map/star badge removed, catalog and empty state present, request history and notifications present.
- Database schema unchanged. Full .NET build, database integration, concurrent service requests and browser testing not run in this environment.
