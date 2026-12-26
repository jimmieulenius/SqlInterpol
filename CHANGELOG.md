# [1.8.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.7.0...v1.8.0) (2026-12-26)


### Bug Fixes

* Correct table names in SQLite E2E test scripts for consistency ([178c9ab](https://github.com/jimmieulenius/SqlInterpol/commit/178c9abcbff7e383579685edb785b8179f3b78ab))
* Enhance E2E test matrix generation and add dialect runner workflow ([e3948e8](https://github.com/jimmieulenius/SqlInterpol/commit/e3948e83daebdfde0fa47f07a80241cdcd62b606))
* Enhance error handling in E2E database connection initialization ([c4c0bd7](https://github.com/jimmieulenius/SqlInterpol/commit/c4c0bd75b47dfa7d5616324124001f27c97f1dd3))
* Improve foreign key, view, table, and generator cleanup in Firebird database reset ([de79402](https://github.com/jimmieulenius/SqlInterpol/commit/de7940211e03b26c7a2270842ed11df601c6c43a))
* Simplify status messages in E2E test matrix summary ([66d89e7](https://github.com/jimmieulenius/SqlInterpol/commit/66d89e7f72e8f2ba92c4a5bc7df16a60e874b507))
* Update .NET SDK version in E2E workflow from 8.0.x to 10.0.x ([abd72f6](https://github.com/jimmieulenius/SqlInterpol/commit/abd72f657fce0c98cc80762d1e494b97d4f29898))
* Update E2E job name format for clarity in dialect testing ([5a7c779](https://github.com/jimmieulenius/SqlInterpol/commit/5a7c7791d2712dba36d74a3fccb35458ecc725a2))
* Update E2E workflow to use .NET SDK version 10.0.x and enhance test matrix discovery ([4c4214d](https://github.com/jimmieulenius/SqlInterpol/commit/4c4214d0e7a0e3ec018a02020f136d66acdf2891))
* Update Firebird database connection string and enhance connection handling in tests ([6f13fa8](https://github.com/jimmieulenius/SqlInterpol/commit/6f13fa8b54164051493ddfa53edda326d1c942ca))
* Update privileges granted to SQLINTERPOL_USER for improved security ([655afd5](https://github.com/jimmieulenius/SqlInterpol/commit/655afd57222be9cd1436f19f33b1be44afdac455))
* Update test data in From_Entity_WithSqlTableNameOnly.sql to use value 1 ([20e04bb](https://github.com/jimmieulenius/SqlInterpol/commit/20e04bb416e74d6261584cec8b188818419c071a))
* Update test data in From_Entity_WithSqlTableNameOnly.sql to use value 2 ([9e7390b](https://github.com/jimmieulenius/SqlInterpol/commit/9e7390bd99e16e936efde13eef68842f0e0313b8))
* Update test data in From_Entity_WithSqlTableNameOnly.sql to use value 2 ([2a959c8](https://github.com/jimmieulenius/SqlInterpol/commit/2a959c81b0488451cd86522b7ba57a40ad687137))


### Features

* Add E2E test suites and data for various SQL dialects including Firebird, MySQL, Oracle, PostgreSQL, SQLite, and SQL Server ([65e7cff](https://github.com/jimmieulenius/SqlInterpol/commit/65e7cff630b6814a10b4c8c6a02ab6ef3d5cfda9))
* Add Oracle E2E test suite with database setup and teardown logic ([2d433ea](https://github.com/jimmieulenius/SqlInterpol/commit/2d433ea0eae0919f3ca2755fd2a176ec70d62945))
* Add SQL Server E2E test suite with schema and table creation scripts ([089f843](https://github.com/jimmieulenius/SqlInterpol/commit/089f8432c6fbd20ce72ea5452e1f406ed45200b1))
* Enhance E2E test fixtures with improved connection string handling and SQL execution support ([f625a46](https://github.com/jimmieulenius/SqlInterpol/commit/f625a464d05880b03add5778557b46bbe60cf324))
* Enhance E2E testing framework for SQLite with new test cases and fixtures ([fe293d2](https://github.com/jimmieulenius/SqlInterpol/commit/fe293d29356ac61193d3b2d9789a74c598615bc5))
* Enhance Oracle syntax rewriter to support RETURNING clause with eligibility checks ([3955ed4](https://github.com/jimmieulenius/SqlInterpol/commit/3955ed4118cd489a11ceaa749869ae95aebfbc63))
* Enhance SQL AOT analysis and processing ([591d707](https://github.com/jimmieulenius/SqlInterpol/commit/591d707dd964d1ef2de0dedd06fb256ca383f833))
* Enhance SQL Interpolation with Collection Handling and Parameter Caching ([e43e9fb](https://github.com/jimmieulenius/SqlInterpol/commit/e43e9fbdc7abc5dcea5bff05f404472aee9b918f))
* Expand E2E testing framework with new SQL suites and automation tasks ([af358d6](https://github.com/jimmieulenius/SqlInterpol/commit/af358d685ad263939b25b3629793abbf13b855ef))
* Implement MySQL E2E test suite with connection handling and database reset logic ([6018132](https://github.com/jimmieulenius/SqlInterpol/commit/601813242b52c0775d04a117bb9aced33ee3743a))
* Introduce E2E testing framework for PostgreSQL with database seeding and configuration hooks ([78ec23e](https://github.com/jimmieulenius/SqlInterpol/commit/78ec23ec77ef2e5be36244aa8008bd3013a31923))
* Introduce parameter handling for SQL queries ([38d0add](https://github.com/jimmieulenius/SqlInterpol/commit/38d0addb7824fae48613b2ee90914ea478f19e2c))
* Introduce SqlSeedKind.None and update E2E test suites to utilize it for improved seed handling ([3e03306](https://github.com/jimmieulenius/SqlInterpol/commit/3e0330605f83b3c358e368b490b77b034c15f1ef))
* Update PostgreSQL dialect to use [@p](https://github.com/p)N-style named parameters for compatibility and improve connection handling in E2E tests ([3fea01a](https://github.com/jimmieulenius/SqlInterpol/commit/3fea01a1d8cec23b55f14feb0297b050adc1e1cf))

# [1.7.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.6.0...v1.7.0) (2026-09-30)


### Features

* Enhance E2E testing framework with new database state validation and refactor test cases ([ffd8434](https://github.com/jimmieulenius/SqlInterpol/commit/ffd84342928ae7c0b62950be826906fd7cfda950))

# [1.6.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.5.0...v1.6.0) (2026-09-30)


### Features

* Enhance PostgreSQL test suite with interface checks and refactor project references ([1ded870](https://github.com/jimmieulenius/SqlInterpol/commit/1ded870fc6df61e9238c9dd7b16acecb3f0b2c6f))

# [1.5.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.4.0...v1.5.0) (2026-09-28)


### Features

* Add support for generated E2E tests and attach necessary project references ([03a3114](https://github.com/jimmieulenius/SqlInterpol/commit/03a31149dcd5b1cef090aacd05e7fb64c6dcc7cf))

# [1.4.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.3.4...v1.4.0) (2026-09-28)


### Features

* Add initial SQL script to create schema "MySchema" ([f87a704](https://github.com/jimmieulenius/SqlInterpol/commit/f87a70465736bd619d0955fe8906fd816897ced9))

## [1.3.4](https://github.com/jimmieulenius/SqlInterpol/compare/v1.3.3...v1.3.4) (2026-09-28)


### Bug Fixes

* Refactor PostgreSqlE2ETests and add project reference for Xunit testing ([39e9dff](https://github.com/jimmieulenius/SqlInterpol/commit/39e9dff07acf2a806159d390d4604a68a7538227))

## [1.3.3](https://github.com/jimmieulenius/SqlInterpol/compare/v1.3.2...v1.3.3) (2026-09-28)


### Bug Fixes

* Add missing Trait attribute to PostgreSqlE2ETests class ([b812ad4](https://github.com/jimmieulenius/SqlInterpol/commit/b812ad4d0a75b5273fb8c69790d8250781714f40))

## [1.3.2](https://github.com/jimmieulenius/SqlInterpol/compare/v1.3.1...v1.3.2) (2026-09-27)


### Bug Fixes

* Correct path for E2E integration tests in workflow configuration ([b50d6c1](https://github.com/jimmieulenius/SqlInterpol/commit/b50d6c130a7ad4526ce4ffd4c7eb52007b2440b5))

## [1.3.1](https://github.com/jimmieulenius/SqlInterpol/compare/v1.3.0...v1.3.1) (2026-09-27)


### Bug Fixes

* Correct null handling for Target parameter in Get-E2EDatabaseMatrix.ps1 ([1ac7d3c](https://github.com/jimmieulenius/SqlInterpol/commit/1ac7d3ca3f74c93c58fdf327c2b8ecb2f21f32f9))

# [1.3.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.2.0...v1.3.0) (2026-09-27)


### Features

* Enhance SQL entity mapping with fluent API and caller argument expressions ([c8590a0](https://github.com/jimmieulenius/SqlInterpol/commit/c8590a02a7d2ef4b185caf314abdd038a08dcde0))

# [1.2.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.1.0...v1.2.0) (2026-09-13)


### Features

* Add sync workflow for documentation updates to wiki ([270e002](https://github.com/jimmieulenius/SqlInterpol/commit/270e00233ada4587567434c3a688f9de443d4d75))

# [1.1.0](https://github.com/jimmieulenius/SqlInterpol/compare/v1.0.1...v1.1.0) (2026-09-12)


### Features

* Add PackageIconUrl for sqlinterpol package in project files ([4c387d2](https://github.com/jimmieulenius/SqlInterpol/commit/4c387d24bd15835aab2cd61d1042c5a5741d151a))

## [1.0.1](https://github.com/jimmieulenius/SqlInterpol/compare/v1.0.0...v1.0.1) (2026-09-12)


### Bug Fixes

* Update asset paths for sqlinterpol icon in project files ([9a6c967](https://github.com/jimmieulenius/SqlInterpol/commit/9a6c967bf751725ef1de1996099efc666a6a83aa))
* Update README.md ([787c29f](https://github.com/jimmieulenius/SqlInterpol/commit/787c29fb9c677718af101f4a716f9a80aefc99db))

# 1.0.0 (2026-09-12)


### Bug Fixes

* Add package icon and update README with CD badge ([334ee98](https://github.com/jimmieulenius/SqlInterpol/commit/334ee9893608fd31ab95090c7051d90d6001eadf))
* Correct IsPackable property in project file ([1d7edf3](https://github.com/jimmieulenius/SqlInterpol/commit/1d7edf386e59d615b67b512b6bb3fab6e3dc5b3e))
* Enforce non-nullable strings for FallbackAlias and default values in SqlSegmentPreprocessor and SqlRewriterHelpers ([91d9947](https://github.com/jimmieulenius/SqlInterpol/commit/91d9947d3df3947095a053d2af515c300ae49804))
* Merge dialect-specific rewriters into user options for enhanced flexibility ([dbdf1ba](https://github.com/jimmieulenius/SqlInterpol/commit/dbdf1baa6bee5bd8d4e8f17422930b8bd88cbb71))
* Update ParametersTestSuite to handle SQL argument binding with warning suppression; adjust MatchesParameters method to accept nullable objects ([c2ccdaa](https://github.com/jimmieulenius/SqlInterpol/commit/c2ccdaab706ad97b153b77d439a771b9fe04da14))
* Update SQL insertion example to use VALUES keyword for clarity ([77c0c67](https://github.com/jimmieulenius/SqlInterpol/commit/77c0c674b624c1d6b4e82cece4c75b16f6739411))
* Update target framework to net8.0 and downgrade package references to version 8.0.0 ([18e2b04](https://github.com/jimmieulenius/SqlInterpol/commit/18e2b049949f230dc3e3e699c238cda99ac203bd))


### Features

* Add AliasProjectionTests and implement SQL alias handling in projections ([2469e98](https://github.com/jimmieulenius/SqlInterpol/commit/2469e98d53cabfbe4124d1bee1450a1417175a29))
* Add analyzers for invalid column selectors and unintentional system method calls in SQL interpolation ([a911510](https://github.com/jimmieulenius/SqlInterpol/commit/a91151020715e635d55a8a4329751a8e5358347e))
* Add analyzers for SQL property validation and enforce interpolated strings in SqlBuilder ([fd7d94e](https://github.com/jimmieulenius/SqlInterpol/commit/fd7d94e1f0394a0335447526817e8e4b72bd7132))
* Add CI workflow for automated build and test process ([2958b73](https://github.com/jimmieulenius/SqlInterpol/commit/2958b73e3f24f1cdda8cc6aef8764da10566875c))
* Add composable subqueries feature with examples to documentation ([c0d62a0](https://github.com/jimmieulenius/SqlInterpol/commit/c0d62a006d2d81c975829a45b4bebfe6826eac18))
* Add constraint rule for invalid SQL keywords following recognized keywords ([44c8c60](https://github.com/jimmieulenius/SqlInterpol/commit/44c8c606e8b40555316623b692aa5ccc6fcc5c4a))
* Add cross-dialect transpilation tests with custom options for various database dialects ([0137378](https://github.com/jimmieulenius/SqlInterpol/commit/0137378c8118f64f6e4fbf7aa56b448a4ce941d2))
* Add CrossDialectSqlTranspilationTests for SQL transpilation scenarios ([e3354df](https://github.com/jimmieulenius/SqlInterpol/commit/e3354df72c3323c0c828e0e6c3bf71e00e926172))
* Add Dapper and Entity Framework Core support with SQL query extensions ([804946d](https://github.com/jimmieulenius/SqlInterpol/commit/804946d81e5ef55d9ad45503e0585b7a8fbcb6e2))
* Add diagnostic check for static class requirement in SqlFragmentGenerator ([5e53193](https://github.com/jimmieulenius/SqlInterpol/commit/5e5319335a9fbcebe70090364a68e201065f5c31))
* Add diagnostics for mismatched SqlTest data members and validate against suite contract interface ([167333e](https://github.com/jimmieulenius/SqlInterpol/commit/167333e86ad5c2b78a46886d3e984beeffe8bde0))
* Add Firebird SQL dialect support and recursive CTE tests ([1df04b9](https://github.com/jimmieulenius/SqlInterpol/commit/1df04b9e16fd51e7261f46437d7f0f2ae651d6f2))
* Add integration tests for CustomDb connection and EF Core dialect resolution; include necessary project files and models ([a83edb0](https://github.com/jimmieulenius/SqlInterpol/commit/a83edb0332ba913f0e2c9169ac3db4448c98b413))
* Add paging functionality with SqlPagingFragment and related tests ([7a34ca4](https://github.com/jimmieulenius/SqlInterpol/commit/7a34ca4296f2374b4a15b738afe2bd7e0cfb96fd))
* Add Select expansion tests and enhance SQL interpolation parser for entity handling ([623b24e](https://github.com/jimmieulenius/SqlInterpol/commit/623b24e2f8058c08d6bc02929fb06c18fe014941))
* Add SQL keyword typo and unsupported dialect feature analyzers ([9272d13](https://github.com/jimmieulenius/SqlInterpol/commit/9272d131432db1ab4250e8beac6617bcad4eb460))
* Add SqlInterpol namespace to usings and update project file structure for better organization ([bb02f42](https://github.com/jimmieulenius/SqlInterpol/commit/bb02f42a55c98aee11e62ec7e15f03fdb6f08ab5))
* Add support for ignored properties in Insert and Update operations with corresponding test cases ([6ed5129](https://github.com/jimmieulenius/SqlInterpol/commit/6ed5129bf754cdf516cbbc90bb1054145b15d2d2))
* Add support for implicit contextual insert/update syntax with vertical layout handling ([a896538](https://github.com/jimmieulenius/SqlInterpol/commit/a8965386731ac08e7dc699237255c43fe3e31718))
* Add support for SELECT DISTINCT in SQL interpolation, including parser updates and tests ([6f551bc](https://github.com/jimmieulenius/SqlInterpol/commit/6f551bcccd534ce95015fbd064042dd1ceaefda3))
* Add tests for entity aliasing in FROM clause and enhance SQL segment rendering logic ([e8bafb1](https://github.com/jimmieulenius/SqlInterpol/commit/e8bafb122ba4ba3c96a7383dc38cc2bafe971ebe))
* Add validation tests for SQL dialects and metadata handling, including error scenarios ([7d16ce8](https://github.com/jimmieulenius/SqlInterpol/commit/7d16ce887af4000d7bbffd8d5a3c36f437ca0834))
* Add Window Function tests for multiple SQL dialects with Wysiwyg assertions ([d890ae8](https://github.com/jimmieulenius/SqlInterpol/commit/d890ae8e18a6b50617b2f80af343da08c29c3bf2))
* Enhance Oracle SQL dialect to support multi-table updates using MERGE syntax ([b6be6db](https://github.com/jimmieulenius/SqlInterpol/commit/b6be6db815c92746dbf5e011ff1c6c50178cb74a))
* Enhance SQL dialects to support RETURNING clause and improve alias handling in parser ([ff24b87](https://github.com/jimmieulenius/SqlInterpol/commit/ff24b872515a1f80b64f51723de3c8fd2d027e17))
* Enhance SQL dynamic fragments and order handling ([96b91dd](https://github.com/jimmieulenius/SqlInterpol/commit/96b91dd8a5e9dd594deb113ce4aa53ef07d5c8c5))
* Enhance SQL Interpol generator with explicit render modes and improved diagnostics ([cdd8a38](https://github.com/jimmieulenius/SqlInterpol/commit/cdd8a384325638920ce14eda4283a7a75c463ba7))
* Enhance SQL Interpolation with CRUD and Template functionalities ([9d8baed](https://github.com/jimmieulenius/SqlInterpol/commit/9d8baed5838dc98216c0c11a4906ad8272a7567b))
* Enhance SQL Interpolation with new models and parser functionality ([263e252](https://github.com/jimmieulenius/SqlInterpol/commit/263e252eed04e184e71258e45275bd1f8edf949d))
* Enhance SQL Interpolation with Upsert and Dynamic Query Capabilities ([2b54dea](https://github.com/jimmieulenius/SqlInterpol/commit/2b54dea325543a48cfb5626221f94304312e60de))
* Enhance SQL parser with value processing and segment handling ([33f3897](https://github.com/jimmieulenius/SqlInterpol/commit/33f38978498a0595d2d3c7d491775f55bcd841c5))
* Enhance SQL parsing and rendering with support for implicit and explicit insert/update syntax, including new segment rewriting logic ([01980c3](https://github.com/jimmieulenius/SqlInterpol/commit/01980c3a1320f9d84c7109f6f477d09b905e0c24))
* Enhance SQL parsing with keyword detection infrastructure and refactor SqlBuilder extensions for improved readability ([2c937ed](https://github.com/jimmieulenius/SqlInterpol/commit/2c937ede08604b2a310bacf4393835e72b728c33))
* Enhance SQL projection and reference models with new properties and classes ([a5dbbc5](https://github.com/jimmieulenius/SqlInterpol/commit/a5dbbc5436dc460ceba3fc99bc9c1ed0dd522a42))
* Enhance SQL test suite generation with improved diagnostics and attribute handling ([c41e460](https://github.com/jimmieulenius/SqlInterpol/commit/c41e4608835f19f7e28a02aa215f162ab448c2c1))
* Expand SQL keyword list to include additional dialects and control flow constructs ([d238f4c](https://github.com/jimmieulenius/SqlInterpol/commit/d238f4c07341ad0c44d9898e98100ea9550ba108))
* Implement ADO.NET extensions for SQL dialect resolution and parameter binding ([5e0baed](https://github.com/jimmieulenius/SqlInterpol/commit/5e0baedb39fafe78ae77a39caf202b7d738f45dd))
* Implement Boolean keyword transpilation and string concatenation operator handling ([d491e7d](https://github.com/jimmieulenius/SqlInterpol/commit/d491e7d9bff6bd46eaf09430d60eb31396cc00d9))
* Implement CustomDb dialect and basic projection tests for SQL generation ([7c50189](https://github.com/jimmieulenius/SqlInterpol/commit/7c50189c29fb21cfce0bbccc3f2e817d975642cc))
* Implement multi-table DELETE support across SQL dialects with corresponding tests ([ac12706](https://github.com/jimmieulenius/SqlInterpol/commit/ac1270660608ff75fd07e5ceec9f82e02e9ea380))
* Implement paging support for Oracle and SQL Server dialects with LIMIT/OFFSET syntax handling ([a8e8e6d](https://github.com/jimmieulenius/SqlInterpol/commit/a8e8e6de788e03acd5e340ccce1b2f3f4fd9bc43))
* Implement SELECT INTO support across SQL dialects with corresponding tests ([dc459a0](https://github.com/jimmieulenius/SqlInterpol/commit/dc459a0d049b67f39d47fa62fc2c2efd4838a520))
* Implement SQL fragment generator and related attribute for dynamic SQL generation ([36e2d6a](https://github.com/jimmieulenius/SqlInterpol/commit/36e2d6a207c7e72360607be4302c1a642bbb60fe))
* Implement SQL interpolation models and query building ([b2fddfe](https://github.com/jimmieulenius/SqlInterpol/commit/b2fddfe6a95b882c5372fcb727cfec06a594b993))
* Implement SQL locking mechanisms with FOR UPDATE and FOR SHARE support ([c3d219f](https://github.com/jimmieulenius/SqlInterpol/commit/c3d219f3a7c31d85c30f6d874629df9777aaff32))
* Implement SQL Select fragment and enhance parsing and rendering logic ([a8a8328](https://github.com/jimmieulenius/SqlInterpol/commit/a8a832817c8ba625040b284e2d576556058a1e46))
* Implement SQL set operations support including EXCEPT and INTERSECT, with parser enhancements and tests ([61c43d0](https://github.com/jimmieulenius/SqlInterpol/commit/61c43d0f2224b9b8314822c44604fae78f8a930c))
* Implement SQL update functionality with assignment fragments and parameter generation ([cd1b01d](https://github.com/jimmieulenius/SqlInterpol/commit/cd1b01d64d7aa067220b1576bfc27f769cd8acae))
* Implement stored procedure support with ANSI-standard CALL syntax and dialect-specific transpilation ([fdcbc76](https://github.com/jimmieulenius/SqlInterpol/commit/fdcbc763563cea0327c1a5348d17a7f2e10ce0ae))
* Implement support for bulk insert syntax and RETURNING clause across multiple SQL dialects ([2fe7f7e](https://github.com/jimmieulenius/SqlInterpol/commit/2fe7f7eafb0fea805c65bfde01ba8e7d7349a5e4))
* Implement XV-SQL (Cross-Vendor SQL) support with comprehensive rewriters and preprocessor rules ([d9885bf](https://github.com/jimmieulenius/SqlInterpol/commit/d9885bf34a01af82714fcfe843f98c1dd1fc76a9))
* Introduce ISqlCollectionFragment interface and refactor related classes for improved collection handling ([ad4391d](https://github.com/jimmieulenius/SqlInterpol/commit/ad4391d1b7dfae86a2ff4d6b8175be16abe7e717))
* Introduce Meta-SQL extension framework with custom keywords and rules ([e4cc0ab](https://github.com/jimmieulenius/SqlInterpol/commit/e4cc0aba203475d2a95c7c1a3c02f186d15e420b))
* Introduce SQL feature support and validation across dialects, including FOR UPDATE, FOR SHARE, and RETURNING ([b71a19a](https://github.com/jimmieulenius/SqlInterpol/commit/b71a19a0552d3b750bff98128190f51bb2345fa0))
* Introduce SQL parser interface and default implementation with dependency injection support ([da82f1a](https://github.com/jimmieulenius/SqlInterpol/commit/da82f1adf110604e0f28e60e4582b9cceea83ec6))
* Introduce SQL template framework with CRUD operations and dialect support ([81cedcc](https://github.com/jimmieulenius/SqlInterpol/commit/81cedccf4f8757c69f48b6ce3192bdaeef4a5831))
* Introduce SqlDialectAttribute for compile-time metadata ([abc0416](https://github.com/jimmieulenius/SqlInterpol/commit/abc04165ec0099822a295818f7d90bc4f1fea2e3))
* Introduce SqlDynamicColumn for deferred column resolution ([9d9f5c5](https://github.com/jimmieulenius/SqlInterpol/commit/9d9f5c504cee07e738029ee11e622c208daafcaa))
* Refactor SQL dialect structure by introducing ISqlDialect interface and SqlDialectKind record; update references across the codebase ([d335bce](https://github.com/jimmieulenius/SqlInterpol/commit/d335bceea7f76384ca9a838b552d92edd0cdd6c7))
* Refactor SQL dialects and enhance test suite structure with new SqlServerLockTestSuite ([d62b1fd](https://github.com/jimmieulenius/SqlInterpol/commit/d62b1fd109d2dfed2a15ea2e22002c79b14ac0a6))
* Remove MariaDB SQL dialect implementation ([f479b8d](https://github.com/jimmieulenius/SqlInterpol/commit/f479b8d01be44de764b7a5a691d067f1ea156257))
* Restructure SQL test suite files and update project references for better organization ([3bfa5c7](https://github.com/jimmieulenius/SqlInterpol/commit/3bfa5c7fe42e6625471e2f6de33caf9d075f1a06))
* Update CI/CD workflows and add semantic release configuration ([22d2fa5](https://github.com/jimmieulenius/SqlInterpol/commit/22d2fa5367d90e87f234251809d1904c0e5b6f80))
* Update LockTestSuite and SqlServerLockTestSuite structure for improved organization and clarity ([c6bc0ce](https://github.com/jimmieulenius/SqlInterpol/commit/c6bc0ce4117db595c0236ade02e8138a28d68e0e))
* Update project files to cross-target .NET 8 and .NET 10; adjust package references for Microsoft.Data.Sqlite and EntityFrameworkCore ([146b5ef](https://github.com/jimmieulenius/SqlInterpol/commit/146b5efbb2562b08d420ece66578ad268fe366c0))
* Update project files to support multiple target frameworks and enhance SQL dialect detection in EF Core extensions ([dc547a0](https://github.com/jimmieulenius/SqlInterpol/commit/dc547a0da5e165c2581a1a4f8785ed65b42b3302))
* Upgrade Microsoft.CodeAnalysis.CSharp to version 4.12.0 for improved performance ([c0ca146](https://github.com/jimmieulenius/SqlInterpol/commit/c0ca146f20ba836dba3657822669fd23ebea8d2b))

# 1.0.0-feature-Update-package-info.1 (2026-09-12)


### Bug Fixes

* Correct IsPackable property in project file ([1d7edf3](https://github.com/jimmieulenius/SqlInterpol/commit/1d7edf386e59d615b67b512b6bb3fab6e3dc5b3e))
* Enforce non-nullable strings for FallbackAlias and default values in SqlSegmentPreprocessor and SqlRewriterHelpers ([91d9947](https://github.com/jimmieulenius/SqlInterpol/commit/91d9947d3df3947095a053d2af515c300ae49804))
* Merge dialect-specific rewriters into user options for enhanced flexibility ([dbdf1ba](https://github.com/jimmieulenius/SqlInterpol/commit/dbdf1baa6bee5bd8d4e8f17422930b8bd88cbb71))
* Update ParametersTestSuite to handle SQL argument binding with warning suppression; adjust MatchesParameters method to accept nullable objects ([c2ccdaa](https://github.com/jimmieulenius/SqlInterpol/commit/c2ccdaab706ad97b153b77d439a771b9fe04da14))
* Update SQL insertion example to use VALUES keyword for clarity ([77c0c67](https://github.com/jimmieulenius/SqlInterpol/commit/77c0c674b624c1d6b4e82cece4c75b16f6739411))
* Update target framework to net8.0 and downgrade package references to version 8.0.0 ([18e2b04](https://github.com/jimmieulenius/SqlInterpol/commit/18e2b049949f230dc3e3e699c238cda99ac203bd))


### Features

* Add AliasProjectionTests and implement SQL alias handling in projections ([2469e98](https://github.com/jimmieulenius/SqlInterpol/commit/2469e98d53cabfbe4124d1bee1450a1417175a29))
* Add analyzers for invalid column selectors and unintentional system method calls in SQL interpolation ([a911510](https://github.com/jimmieulenius/SqlInterpol/commit/a91151020715e635d55a8a4329751a8e5358347e))
* Add analyzers for SQL property validation and enforce interpolated strings in SqlBuilder ([fd7d94e](https://github.com/jimmieulenius/SqlInterpol/commit/fd7d94e1f0394a0335447526817e8e4b72bd7132))
* Add CI workflow for automated build and test process ([2958b73](https://github.com/jimmieulenius/SqlInterpol/commit/2958b73e3f24f1cdda8cc6aef8764da10566875c))
* Add composable subqueries feature with examples to documentation ([c0d62a0](https://github.com/jimmieulenius/SqlInterpol/commit/c0d62a006d2d81c975829a45b4bebfe6826eac18))
* Add constraint rule for invalid SQL keywords following recognized keywords ([44c8c60](https://github.com/jimmieulenius/SqlInterpol/commit/44c8c606e8b40555316623b692aa5ccc6fcc5c4a))
* Add cross-dialect transpilation tests with custom options for various database dialects ([0137378](https://github.com/jimmieulenius/SqlInterpol/commit/0137378c8118f64f6e4fbf7aa56b448a4ce941d2))
* Add CrossDialectSqlTranspilationTests for SQL transpilation scenarios ([e3354df](https://github.com/jimmieulenius/SqlInterpol/commit/e3354df72c3323c0c828e0e6c3bf71e00e926172))
* Add Dapper and Entity Framework Core support with SQL query extensions ([804946d](https://github.com/jimmieulenius/SqlInterpol/commit/804946d81e5ef55d9ad45503e0585b7a8fbcb6e2))
* Add diagnostic check for static class requirement in SqlFragmentGenerator ([5e53193](https://github.com/jimmieulenius/SqlInterpol/commit/5e5319335a9fbcebe70090364a68e201065f5c31))
* Add diagnostics for mismatched SqlTest data members and validate against suite contract interface ([167333e](https://github.com/jimmieulenius/SqlInterpol/commit/167333e86ad5c2b78a46886d3e984beeffe8bde0))
* Add Firebird SQL dialect support and recursive CTE tests ([1df04b9](https://github.com/jimmieulenius/SqlInterpol/commit/1df04b9e16fd51e7261f46437d7f0f2ae651d6f2))
* Add integration tests for CustomDb connection and EF Core dialect resolution; include necessary project files and models ([a83edb0](https://github.com/jimmieulenius/SqlInterpol/commit/a83edb0332ba913f0e2c9169ac3db4448c98b413))
* Add paging functionality with SqlPagingFragment and related tests ([7a34ca4](https://github.com/jimmieulenius/SqlInterpol/commit/7a34ca4296f2374b4a15b738afe2bd7e0cfb96fd))
* Add Select expansion tests and enhance SQL interpolation parser for entity handling ([623b24e](https://github.com/jimmieulenius/SqlInterpol/commit/623b24e2f8058c08d6bc02929fb06c18fe014941))
* Add SQL keyword typo and unsupported dialect feature analyzers ([9272d13](https://github.com/jimmieulenius/SqlInterpol/commit/9272d131432db1ab4250e8beac6617bcad4eb460))
* Add SqlInterpol namespace to usings and update project file structure for better organization ([bb02f42](https://github.com/jimmieulenius/SqlInterpol/commit/bb02f42a55c98aee11e62ec7e15f03fdb6f08ab5))
* Add support for ignored properties in Insert and Update operations with corresponding test cases ([6ed5129](https://github.com/jimmieulenius/SqlInterpol/commit/6ed5129bf754cdf516cbbc90bb1054145b15d2d2))
* Add support for implicit contextual insert/update syntax with vertical layout handling ([a896538](https://github.com/jimmieulenius/SqlInterpol/commit/a8965386731ac08e7dc699237255c43fe3e31718))
* Add support for SELECT DISTINCT in SQL interpolation, including parser updates and tests ([6f551bc](https://github.com/jimmieulenius/SqlInterpol/commit/6f551bcccd534ce95015fbd064042dd1ceaefda3))
* Add tests for entity aliasing in FROM clause and enhance SQL segment rendering logic ([e8bafb1](https://github.com/jimmieulenius/SqlInterpol/commit/e8bafb122ba4ba3c96a7383dc38cc2bafe971ebe))
* Add validation tests for SQL dialects and metadata handling, including error scenarios ([7d16ce8](https://github.com/jimmieulenius/SqlInterpol/commit/7d16ce887af4000d7bbffd8d5a3c36f437ca0834))
* Add Window Function tests for multiple SQL dialects with Wysiwyg assertions ([d890ae8](https://github.com/jimmieulenius/SqlInterpol/commit/d890ae8e18a6b50617b2f80af343da08c29c3bf2))
* Enhance Oracle SQL dialect to support multi-table updates using MERGE syntax ([b6be6db](https://github.com/jimmieulenius/SqlInterpol/commit/b6be6db815c92746dbf5e011ff1c6c50178cb74a))
* Enhance SQL dialects to support RETURNING clause and improve alias handling in parser ([ff24b87](https://github.com/jimmieulenius/SqlInterpol/commit/ff24b872515a1f80b64f51723de3c8fd2d027e17))
* Enhance SQL dynamic fragments and order handling ([96b91dd](https://github.com/jimmieulenius/SqlInterpol/commit/96b91dd8a5e9dd594deb113ce4aa53ef07d5c8c5))
* Enhance SQL Interpol generator with explicit render modes and improved diagnostics ([cdd8a38](https://github.com/jimmieulenius/SqlInterpol/commit/cdd8a384325638920ce14eda4283a7a75c463ba7))
* Enhance SQL Interpolation with CRUD and Template functionalities ([9d8baed](https://github.com/jimmieulenius/SqlInterpol/commit/9d8baed5838dc98216c0c11a4906ad8272a7567b))
* Enhance SQL Interpolation with new models and parser functionality ([263e252](https://github.com/jimmieulenius/SqlInterpol/commit/263e252eed04e184e71258e45275bd1f8edf949d))
* Enhance SQL Interpolation with Upsert and Dynamic Query Capabilities ([2b54dea](https://github.com/jimmieulenius/SqlInterpol/commit/2b54dea325543a48cfb5626221f94304312e60de))
* Enhance SQL parser with value processing and segment handling ([33f3897](https://github.com/jimmieulenius/SqlInterpol/commit/33f38978498a0595d2d3c7d491775f55bcd841c5))
* Enhance SQL parsing and rendering with support for implicit and explicit insert/update syntax, including new segment rewriting logic ([01980c3](https://github.com/jimmieulenius/SqlInterpol/commit/01980c3a1320f9d84c7109f6f477d09b905e0c24))
* Enhance SQL parsing with keyword detection infrastructure and refactor SqlBuilder extensions for improved readability ([2c937ed](https://github.com/jimmieulenius/SqlInterpol/commit/2c937ede08604b2a310bacf4393835e72b728c33))
* Enhance SQL projection and reference models with new properties and classes ([a5dbbc5](https://github.com/jimmieulenius/SqlInterpol/commit/a5dbbc5436dc460ceba3fc99bc9c1ed0dd522a42))
* Enhance SQL test suite generation with improved diagnostics and attribute handling ([c41e460](https://github.com/jimmieulenius/SqlInterpol/commit/c41e4608835f19f7e28a02aa215f162ab448c2c1))
* Expand SQL keyword list to include additional dialects and control flow constructs ([d238f4c](https://github.com/jimmieulenius/SqlInterpol/commit/d238f4c07341ad0c44d9898e98100ea9550ba108))
* Implement ADO.NET extensions for SQL dialect resolution and parameter binding ([5e0baed](https://github.com/jimmieulenius/SqlInterpol/commit/5e0baedb39fafe78ae77a39caf202b7d738f45dd))
* Implement Boolean keyword transpilation and string concatenation operator handling ([d491e7d](https://github.com/jimmieulenius/SqlInterpol/commit/d491e7d9bff6bd46eaf09430d60eb31396cc00d9))
* Implement CustomDb dialect and basic projection tests for SQL generation ([7c50189](https://github.com/jimmieulenius/SqlInterpol/commit/7c50189c29fb21cfce0bbccc3f2e817d975642cc))
* Implement multi-table DELETE support across SQL dialects with corresponding tests ([ac12706](https://github.com/jimmieulenius/SqlInterpol/commit/ac1270660608ff75fd07e5ceec9f82e02e9ea380))
* Implement paging support for Oracle and SQL Server dialects with LIMIT/OFFSET syntax handling ([a8e8e6d](https://github.com/jimmieulenius/SqlInterpol/commit/a8e8e6de788e03acd5e340ccce1b2f3f4fd9bc43))
* Implement SELECT INTO support across SQL dialects with corresponding tests ([dc459a0](https://github.com/jimmieulenius/SqlInterpol/commit/dc459a0d049b67f39d47fa62fc2c2efd4838a520))
* Implement SQL fragment generator and related attribute for dynamic SQL generation ([36e2d6a](https://github.com/jimmieulenius/SqlInterpol/commit/36e2d6a207c7e72360607be4302c1a642bbb60fe))
* Implement SQL interpolation models and query building ([b2fddfe](https://github.com/jimmieulenius/SqlInterpol/commit/b2fddfe6a95b882c5372fcb727cfec06a594b993))
* Implement SQL locking mechanisms with FOR UPDATE and FOR SHARE support ([c3d219f](https://github.com/jimmieulenius/SqlInterpol/commit/c3d219f3a7c31d85c30f6d874629df9777aaff32))
* Implement SQL Select fragment and enhance parsing and rendering logic ([a8a8328](https://github.com/jimmieulenius/SqlInterpol/commit/a8a832817c8ba625040b284e2d576556058a1e46))
* Implement SQL set operations support including EXCEPT and INTERSECT, with parser enhancements and tests ([61c43d0](https://github.com/jimmieulenius/SqlInterpol/commit/61c43d0f2224b9b8314822c44604fae78f8a930c))
* Implement SQL update functionality with assignment fragments and parameter generation ([cd1b01d](https://github.com/jimmieulenius/SqlInterpol/commit/cd1b01d64d7aa067220b1576bfc27f769cd8acae))
* Implement stored procedure support with ANSI-standard CALL syntax and dialect-specific transpilation ([fdcbc76](https://github.com/jimmieulenius/SqlInterpol/commit/fdcbc763563cea0327c1a5348d17a7f2e10ce0ae))
* Implement support for bulk insert syntax and RETURNING clause across multiple SQL dialects ([2fe7f7e](https://github.com/jimmieulenius/SqlInterpol/commit/2fe7f7eafb0fea805c65bfde01ba8e7d7349a5e4))
* Implement XV-SQL (Cross-Vendor SQL) support with comprehensive rewriters and preprocessor rules ([d9885bf](https://github.com/jimmieulenius/SqlInterpol/commit/d9885bf34a01af82714fcfe843f98c1dd1fc76a9))
* Introduce ISqlCollectionFragment interface and refactor related classes for improved collection handling ([ad4391d](https://github.com/jimmieulenius/SqlInterpol/commit/ad4391d1b7dfae86a2ff4d6b8175be16abe7e717))
* Introduce Meta-SQL extension framework with custom keywords and rules ([e4cc0ab](https://github.com/jimmieulenius/SqlInterpol/commit/e4cc0aba203475d2a95c7c1a3c02f186d15e420b))
* Introduce SQL feature support and validation across dialects, including FOR UPDATE, FOR SHARE, and RETURNING ([b71a19a](https://github.com/jimmieulenius/SqlInterpol/commit/b71a19a0552d3b750bff98128190f51bb2345fa0))
* Introduce SQL parser interface and default implementation with dependency injection support ([da82f1a](https://github.com/jimmieulenius/SqlInterpol/commit/da82f1adf110604e0f28e60e4582b9cceea83ec6))
* Introduce SQL template framework with CRUD operations and dialect support ([81cedcc](https://github.com/jimmieulenius/SqlInterpol/commit/81cedccf4f8757c69f48b6ce3192bdaeef4a5831))
* Introduce SqlDialectAttribute for compile-time metadata ([abc0416](https://github.com/jimmieulenius/SqlInterpol/commit/abc04165ec0099822a295818f7d90bc4f1fea2e3))
* Introduce SqlDynamicColumn for deferred column resolution ([9d9f5c5](https://github.com/jimmieulenius/SqlInterpol/commit/9d9f5c504cee07e738029ee11e622c208daafcaa))
* Refactor SQL dialect structure by introducing ISqlDialect interface and SqlDialectKind record; update references across the codebase ([d335bce](https://github.com/jimmieulenius/SqlInterpol/commit/d335bceea7f76384ca9a838b552d92edd0cdd6c7))
* Refactor SQL dialects and enhance test suite structure with new SqlServerLockTestSuite ([d62b1fd](https://github.com/jimmieulenius/SqlInterpol/commit/d62b1fd109d2dfed2a15ea2e22002c79b14ac0a6))
* Remove MariaDB SQL dialect implementation ([f479b8d](https://github.com/jimmieulenius/SqlInterpol/commit/f479b8d01be44de764b7a5a691d067f1ea156257))
* Restructure SQL test suite files and update project references for better organization ([3bfa5c7](https://github.com/jimmieulenius/SqlInterpol/commit/3bfa5c7fe42e6625471e2f6de33caf9d075f1a06))
* Update CI/CD workflows and add semantic release configuration ([22d2fa5](https://github.com/jimmieulenius/SqlInterpol/commit/22d2fa5367d90e87f234251809d1904c0e5b6f80))
* Update LockTestSuite and SqlServerLockTestSuite structure for improved organization and clarity ([c6bc0ce](https://github.com/jimmieulenius/SqlInterpol/commit/c6bc0ce4117db595c0236ade02e8138a28d68e0e))
* Update project files to cross-target .NET 8 and .NET 10; adjust package references for Microsoft.Data.Sqlite and EntityFrameworkCore ([146b5ef](https://github.com/jimmieulenius/SqlInterpol/commit/146b5efbb2562b08d420ece66578ad268fe366c0))
* Update project files to support multiple target frameworks and enhance SQL dialect detection in EF Core extensions ([dc547a0](https://github.com/jimmieulenius/SqlInterpol/commit/dc547a0da5e165c2581a1a4f8785ed65b42b3302))
* Upgrade Microsoft.CodeAnalysis.CSharp to version 4.12.0 for improved performance ([c0ca146](https://github.com/jimmieulenius/SqlInterpol/commit/c0ca146f20ba836dba3657822669fd23ebea8d2b))

# 1.0.0 (2026-09-12)


### Bug Fixes

* Enforce non-nullable strings for FallbackAlias and default values in SqlSegmentPreprocessor and SqlRewriterHelpers ([91d9947](https://github.com/jimmieulenius/SqlInterpol/commit/91d9947d3df3947095a053d2af515c300ae49804))
* Merge dialect-specific rewriters into user options for enhanced flexibility ([dbdf1ba](https://github.com/jimmieulenius/SqlInterpol/commit/dbdf1baa6bee5bd8d4e8f17422930b8bd88cbb71))
* Update ParametersTestSuite to handle SQL argument binding with warning suppression; adjust MatchesParameters method to accept nullable objects ([c2ccdaa](https://github.com/jimmieulenius/SqlInterpol/commit/c2ccdaab706ad97b153b77d439a771b9fe04da14))
* Update SQL insertion example to use VALUES keyword for clarity ([77c0c67](https://github.com/jimmieulenius/SqlInterpol/commit/77c0c674b624c1d6b4e82cece4c75b16f6739411))
* Update target framework to net8.0 and downgrade package references to version 8.0.0 ([18e2b04](https://github.com/jimmieulenius/SqlInterpol/commit/18e2b049949f230dc3e3e699c238cda99ac203bd))


### Features

* Add AliasProjectionTests and implement SQL alias handling in projections ([2469e98](https://github.com/jimmieulenius/SqlInterpol/commit/2469e98d53cabfbe4124d1bee1450a1417175a29))
* Add analyzers for invalid column selectors and unintentional system method calls in SQL interpolation ([a911510](https://github.com/jimmieulenius/SqlInterpol/commit/a91151020715e635d55a8a4329751a8e5358347e))
* Add analyzers for SQL property validation and enforce interpolated strings in SqlBuilder ([fd7d94e](https://github.com/jimmieulenius/SqlInterpol/commit/fd7d94e1f0394a0335447526817e8e4b72bd7132))
* Add CI workflow for automated build and test process ([2958b73](https://github.com/jimmieulenius/SqlInterpol/commit/2958b73e3f24f1cdda8cc6aef8764da10566875c))
* Add composable subqueries feature with examples to documentation ([c0d62a0](https://github.com/jimmieulenius/SqlInterpol/commit/c0d62a006d2d81c975829a45b4bebfe6826eac18))
* Add constraint rule for invalid SQL keywords following recognized keywords ([44c8c60](https://github.com/jimmieulenius/SqlInterpol/commit/44c8c606e8b40555316623b692aa5ccc6fcc5c4a))
* Add cross-dialect transpilation tests with custom options for various database dialects ([0137378](https://github.com/jimmieulenius/SqlInterpol/commit/0137378c8118f64f6e4fbf7aa56b448a4ce941d2))
* Add CrossDialectSqlTranspilationTests for SQL transpilation scenarios ([e3354df](https://github.com/jimmieulenius/SqlInterpol/commit/e3354df72c3323c0c828e0e6c3bf71e00e926172))
* Add Dapper and Entity Framework Core support with SQL query extensions ([804946d](https://github.com/jimmieulenius/SqlInterpol/commit/804946d81e5ef55d9ad45503e0585b7a8fbcb6e2))
* Add diagnostic check for static class requirement in SqlFragmentGenerator ([5e53193](https://github.com/jimmieulenius/SqlInterpol/commit/5e5319335a9fbcebe70090364a68e201065f5c31))
* Add diagnostics for mismatched SqlTest data members and validate against suite contract interface ([167333e](https://github.com/jimmieulenius/SqlInterpol/commit/167333e86ad5c2b78a46886d3e984beeffe8bde0))
* Add Firebird SQL dialect support and recursive CTE tests ([1df04b9](https://github.com/jimmieulenius/SqlInterpol/commit/1df04b9e16fd51e7261f46437d7f0f2ae651d6f2))
* Add integration tests for CustomDb connection and EF Core dialect resolution; include necessary project files and models ([a83edb0](https://github.com/jimmieulenius/SqlInterpol/commit/a83edb0332ba913f0e2c9169ac3db4448c98b413))
* Add paging functionality with SqlPagingFragment and related tests ([7a34ca4](https://github.com/jimmieulenius/SqlInterpol/commit/7a34ca4296f2374b4a15b738afe2bd7e0cfb96fd))
* Add Select expansion tests and enhance SQL interpolation parser for entity handling ([623b24e](https://github.com/jimmieulenius/SqlInterpol/commit/623b24e2f8058c08d6bc02929fb06c18fe014941))
* Add SQL keyword typo and unsupported dialect feature analyzers ([9272d13](https://github.com/jimmieulenius/SqlInterpol/commit/9272d131432db1ab4250e8beac6617bcad4eb460))
* Add SqlInterpol namespace to usings and update project file structure for better organization ([bb02f42](https://github.com/jimmieulenius/SqlInterpol/commit/bb02f42a55c98aee11e62ec7e15f03fdb6f08ab5))
* Add support for ignored properties in Insert and Update operations with corresponding test cases ([6ed5129](https://github.com/jimmieulenius/SqlInterpol/commit/6ed5129bf754cdf516cbbc90bb1054145b15d2d2))
* Add support for implicit contextual insert/update syntax with vertical layout handling ([a896538](https://github.com/jimmieulenius/SqlInterpol/commit/a8965386731ac08e7dc699237255c43fe3e31718))
* Add support for SELECT DISTINCT in SQL interpolation, including parser updates and tests ([6f551bc](https://github.com/jimmieulenius/SqlInterpol/commit/6f551bcccd534ce95015fbd064042dd1ceaefda3))
* Add tests for entity aliasing in FROM clause and enhance SQL segment rendering logic ([e8bafb1](https://github.com/jimmieulenius/SqlInterpol/commit/e8bafb122ba4ba3c96a7383dc38cc2bafe971ebe))
* Add validation tests for SQL dialects and metadata handling, including error scenarios ([7d16ce8](https://github.com/jimmieulenius/SqlInterpol/commit/7d16ce887af4000d7bbffd8d5a3c36f437ca0834))
* Add Window Function tests for multiple SQL dialects with Wysiwyg assertions ([d890ae8](https://github.com/jimmieulenius/SqlInterpol/commit/d890ae8e18a6b50617b2f80af343da08c29c3bf2))
* Enhance Oracle SQL dialect to support multi-table updates using MERGE syntax ([b6be6db](https://github.com/jimmieulenius/SqlInterpol/commit/b6be6db815c92746dbf5e011ff1c6c50178cb74a))
* Enhance SQL dialects to support RETURNING clause and improve alias handling in parser ([ff24b87](https://github.com/jimmieulenius/SqlInterpol/commit/ff24b872515a1f80b64f51723de3c8fd2d027e17))
* Enhance SQL dynamic fragments and order handling ([96b91dd](https://github.com/jimmieulenius/SqlInterpol/commit/96b91dd8a5e9dd594deb113ce4aa53ef07d5c8c5))
* Enhance SQL Interpol generator with explicit render modes and improved diagnostics ([cdd8a38](https://github.com/jimmieulenius/SqlInterpol/commit/cdd8a384325638920ce14eda4283a7a75c463ba7))
* Enhance SQL Interpolation with CRUD and Template functionalities ([9d8baed](https://github.com/jimmieulenius/SqlInterpol/commit/9d8baed5838dc98216c0c11a4906ad8272a7567b))
* Enhance SQL Interpolation with new models and parser functionality ([263e252](https://github.com/jimmieulenius/SqlInterpol/commit/263e252eed04e184e71258e45275bd1f8edf949d))
* Enhance SQL Interpolation with Upsert and Dynamic Query Capabilities ([2b54dea](https://github.com/jimmieulenius/SqlInterpol/commit/2b54dea325543a48cfb5626221f94304312e60de))
* Enhance SQL parser with value processing and segment handling ([33f3897](https://github.com/jimmieulenius/SqlInterpol/commit/33f38978498a0595d2d3c7d491775f55bcd841c5))
* Enhance SQL parsing and rendering with support for implicit and explicit insert/update syntax, including new segment rewriting logic ([01980c3](https://github.com/jimmieulenius/SqlInterpol/commit/01980c3a1320f9d84c7109f6f477d09b905e0c24))
* Enhance SQL parsing with keyword detection infrastructure and refactor SqlBuilder extensions for improved readability ([2c937ed](https://github.com/jimmieulenius/SqlInterpol/commit/2c937ede08604b2a310bacf4393835e72b728c33))
* Enhance SQL projection and reference models with new properties and classes ([a5dbbc5](https://github.com/jimmieulenius/SqlInterpol/commit/a5dbbc5436dc460ceba3fc99bc9c1ed0dd522a42))
* Enhance SQL test suite generation with improved diagnostics and attribute handling ([c41e460](https://github.com/jimmieulenius/SqlInterpol/commit/c41e4608835f19f7e28a02aa215f162ab448c2c1))
* Expand SQL keyword list to include additional dialects and control flow constructs ([d238f4c](https://github.com/jimmieulenius/SqlInterpol/commit/d238f4c07341ad0c44d9898e98100ea9550ba108))
* Implement ADO.NET extensions for SQL dialect resolution and parameter binding ([5e0baed](https://github.com/jimmieulenius/SqlInterpol/commit/5e0baedb39fafe78ae77a39caf202b7d738f45dd))
* Implement Boolean keyword transpilation and string concatenation operator handling ([d491e7d](https://github.com/jimmieulenius/SqlInterpol/commit/d491e7d9bff6bd46eaf09430d60eb31396cc00d9))
* Implement CustomDb dialect and basic projection tests for SQL generation ([7c50189](https://github.com/jimmieulenius/SqlInterpol/commit/7c50189c29fb21cfce0bbccc3f2e817d975642cc))
* Implement multi-table DELETE support across SQL dialects with corresponding tests ([ac12706](https://github.com/jimmieulenius/SqlInterpol/commit/ac1270660608ff75fd07e5ceec9f82e02e9ea380))
* Implement paging support for Oracle and SQL Server dialects with LIMIT/OFFSET syntax handling ([a8e8e6d](https://github.com/jimmieulenius/SqlInterpol/commit/a8e8e6de788e03acd5e340ccce1b2f3f4fd9bc43))
* Implement SELECT INTO support across SQL dialects with corresponding tests ([dc459a0](https://github.com/jimmieulenius/SqlInterpol/commit/dc459a0d049b67f39d47fa62fc2c2efd4838a520))
* Implement SQL fragment generator and related attribute for dynamic SQL generation ([36e2d6a](https://github.com/jimmieulenius/SqlInterpol/commit/36e2d6a207c7e72360607be4302c1a642bbb60fe))
* Implement SQL interpolation models and query building ([b2fddfe](https://github.com/jimmieulenius/SqlInterpol/commit/b2fddfe6a95b882c5372fcb727cfec06a594b993))
* Implement SQL locking mechanisms with FOR UPDATE and FOR SHARE support ([c3d219f](https://github.com/jimmieulenius/SqlInterpol/commit/c3d219f3a7c31d85c30f6d874629df9777aaff32))
* Implement SQL Select fragment and enhance parsing and rendering logic ([a8a8328](https://github.com/jimmieulenius/SqlInterpol/commit/a8a832817c8ba625040b284e2d576556058a1e46))
* Implement SQL set operations support including EXCEPT and INTERSECT, with parser enhancements and tests ([61c43d0](https://github.com/jimmieulenius/SqlInterpol/commit/61c43d0f2224b9b8314822c44604fae78f8a930c))
* Implement SQL update functionality with assignment fragments and parameter generation ([cd1b01d](https://github.com/jimmieulenius/SqlInterpol/commit/cd1b01d64d7aa067220b1576bfc27f769cd8acae))
* Implement stored procedure support with ANSI-standard CALL syntax and dialect-specific transpilation ([fdcbc76](https://github.com/jimmieulenius/SqlInterpol/commit/fdcbc763563cea0327c1a5348d17a7f2e10ce0ae))
* Implement support for bulk insert syntax and RETURNING clause across multiple SQL dialects ([2fe7f7e](https://github.com/jimmieulenius/SqlInterpol/commit/2fe7f7eafb0fea805c65bfde01ba8e7d7349a5e4))
* Implement XV-SQL (Cross-Vendor SQL) support with comprehensive rewriters and preprocessor rules ([d9885bf](https://github.com/jimmieulenius/SqlInterpol/commit/d9885bf34a01af82714fcfe843f98c1dd1fc76a9))
* Introduce ISqlCollectionFragment interface and refactor related classes for improved collection handling ([ad4391d](https://github.com/jimmieulenius/SqlInterpol/commit/ad4391d1b7dfae86a2ff4d6b8175be16abe7e717))
* Introduce Meta-SQL extension framework with custom keywords and rules ([e4cc0ab](https://github.com/jimmieulenius/SqlInterpol/commit/e4cc0aba203475d2a95c7c1a3c02f186d15e420b))
* Introduce SQL feature support and validation across dialects, including FOR UPDATE, FOR SHARE, and RETURNING ([b71a19a](https://github.com/jimmieulenius/SqlInterpol/commit/b71a19a0552d3b750bff98128190f51bb2345fa0))
* Introduce SQL parser interface and default implementation with dependency injection support ([da82f1a](https://github.com/jimmieulenius/SqlInterpol/commit/da82f1adf110604e0f28e60e4582b9cceea83ec6))
* Introduce SQL template framework with CRUD operations and dialect support ([81cedcc](https://github.com/jimmieulenius/SqlInterpol/commit/81cedccf4f8757c69f48b6ce3192bdaeef4a5831))
* Introduce SqlDialectAttribute for compile-time metadata ([abc0416](https://github.com/jimmieulenius/SqlInterpol/commit/abc04165ec0099822a295818f7d90bc4f1fea2e3))
* Introduce SqlDynamicColumn for deferred column resolution ([9d9f5c5](https://github.com/jimmieulenius/SqlInterpol/commit/9d9f5c504cee07e738029ee11e622c208daafcaa))
* Refactor SQL dialect structure by introducing ISqlDialect interface and SqlDialectKind record; update references across the codebase ([d335bce](https://github.com/jimmieulenius/SqlInterpol/commit/d335bceea7f76384ca9a838b552d92edd0cdd6c7))
* Refactor SQL dialects and enhance test suite structure with new SqlServerLockTestSuite ([d62b1fd](https://github.com/jimmieulenius/SqlInterpol/commit/d62b1fd109d2dfed2a15ea2e22002c79b14ac0a6))
* Remove MariaDB SQL dialect implementation ([f479b8d](https://github.com/jimmieulenius/SqlInterpol/commit/f479b8d01be44de764b7a5a691d067f1ea156257))
* Restructure SQL test suite files and update project references for better organization ([3bfa5c7](https://github.com/jimmieulenius/SqlInterpol/commit/3bfa5c7fe42e6625471e2f6de33caf9d075f1a06))
* Update CI/CD workflows and add semantic release configuration ([22d2fa5](https://github.com/jimmieulenius/SqlInterpol/commit/22d2fa5367d90e87f234251809d1904c0e5b6f80))
* Update LockTestSuite and SqlServerLockTestSuite structure for improved organization and clarity ([c6bc0ce](https://github.com/jimmieulenius/SqlInterpol/commit/c6bc0ce4117db595c0236ade02e8138a28d68e0e))
* Update project files to cross-target .NET 8 and .NET 10; adjust package references for Microsoft.Data.Sqlite and EntityFrameworkCore ([146b5ef](https://github.com/jimmieulenius/SqlInterpol/commit/146b5efbb2562b08d420ece66578ad268fe366c0))
* Update project files to support multiple target frameworks and enhance SQL dialect detection in EF Core extensions ([dc547a0](https://github.com/jimmieulenius/SqlInterpol/commit/dc547a0da5e165c2581a1a4f8785ed65b42b3302))
* Upgrade Microsoft.CodeAnalysis.CSharp to version 4.12.0 for improved performance ([c0ca146](https://github.com/jimmieulenius/SqlInterpol/commit/c0ca146f20ba836dba3657822669fd23ebea8d2b))
