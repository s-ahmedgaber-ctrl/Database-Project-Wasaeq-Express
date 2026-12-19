-- ---------------------------------------------------------------
-- T18_DemoAccounts.sql   (run AFTER T18.sql)
-- Gives every sample account a real, working password so the web
-- application can log in with them.
--
--   Password for ALL sample accounts:  Test@1234
--
-- Hash format = PasswordHasher.Hash() in the web app
-- (PBKDF2-SHA256, 100000 iterations):  iterations.salt.hash
-- All demo accounts share one salt - fine for sample data only;
-- accounts created through the Register page get their own salt.
--
-- Log in with the email OR the username, e.g.:
--   sara.hassan  / client12 ... client31   (Client)
--   courier04 ... courier09, courier61 ... courier74   (Courier)
--   admin41 ... admin60                    (Admin)
-- ---------------------------------------------------------------
USE WasaeqExpress;
GO

UPDATE Wasaeq.[USER]
SET password_hash = '100000.4CVJVtk4j8jPh1FEvspw2Q==.40RDy1QcB12N7cUd3d0WgXl2zCeECaO3dBobAHxmskw='
WHERE password_hash LIKE 'HASH_PLACEHOLDER%';
GO

SELECT COUNT(*) AS accounts_with_demo_password
FROM Wasaeq.[USER]
WHERE password_hash = '100000.4CVJVtk4j8jPh1FEvspw2Q==.40RDy1QcB12N7cUd3d0WgXl2zCeECaO3dBobAHxmskw=';
GO

-- Optional: make an account Pending to demo the approval flow
-- (login is refused until an admin sets account_status = 'Active'):
-- UPDATE Wasaeq.[USER] SET account_status = 'Pending' WHERE username = 'client31';
