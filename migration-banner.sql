START TRANSACTION;
ALTER TABLE `rp_titles` ADD `BannerFileName` varchar(300) CHARACTER SET utf8mb4 NULL;

INSERT INTO `rp_migrations_history` (`MigrationId`, `ProductVersion`)
VALUES ('20261229093855_AddTitleBanner', '9.0.23');

COMMIT;

