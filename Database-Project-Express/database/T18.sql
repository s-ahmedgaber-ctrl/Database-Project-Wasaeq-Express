-- --------------------Table Creation -------------------
USE master;
GO

IF DB_ID('WasaeqExpress') IS NOT NULL
BEGIN
    ALTER DATABASE WasaeqExpress
    SET SINGLE_USER WITH ROLLBACK IMMEDIATE;

    DROP DATABASE WasaeqExpress;
END;
GO

CREATE DATABASE WasaeqExpress;
GO


USE WasaeqExpress;
GO


CREATE SCHEMA Wasaeq;
GO

-- 1. USER

CREATE TABLE Wasaeq.[USER] (
    user_id INT,
    username VARCHAR(50) NOT NULL,
    full_name VARCHAR(100) NOT NULL,
    email VARCHAR(100) UNIQUE NOT NULL,
    password_hash VARCHAR(255) NOT NULL,
    phone VARCHAR(20),
    account_status VARCHAR(20),
    created_at DATETIME,
    approved_by_admin_id INT,
    approved_at DATETIME,

    PRIMARY KEY (user_id)
);


-- 2. CLIENT

CREATE TABLE Wasaeq.CLIENT (
    user_id INT,
    national_id VARCHAR(20) UNIQUE,
    default_street VARCHAR(100),
    default_district VARCHAR(100),
    default_city VARCHAR(100),

    PRIMARY KEY (user_id),
    FOREIGN KEY (user_id)
        REFERENCES Wasaeq.[USER](user_id)
);


-- 3. COURIER

CREATE TABLE Wasaeq.COURIER (
    user_id INT,
    vehicle_type VARCHAR(50),
    duty_status VARCHAR(20),
    rating DECIMAL(3,2),

    PRIMARY KEY (user_id),
    FOREIGN KEY (user_id)
        REFERENCES Wasaeq.[USER](user_id)
);


-- 4. ADMIN

CREATE TABLE Wasaeq.ADMIN (
    user_id INT,
    department VARCHAR(100),
    privilege_level VARCHAR(50),

    PRIMARY KEY (user_id),
    FOREIGN KEY (user_id)
        REFERENCES Wasaeq.[USER](user_id)
);


ALTER TABLE Wasaeq.[USER]
ADD FOREIGN KEY (approved_by_admin_id)
    REFERENCES Wasaeq.ADMIN(user_id);


-- 5. SERVICE_ZONE

CREATE TABLE Wasaeq.SERVICE_ZONE (
    zone_id INT,
    zone_name VARCHAR(100),
    city VARCHAR(100),

    PRIMARY KEY (zone_id)
);


-- 6. SERVICE_ZONE_DISTRICT

CREATE TABLE Wasaeq.SERVICE_ZONE_DISTRICT (
    zone_id INT,
    district VARCHAR(100),

    PRIMARY KEY (zone_id, district),
    FOREIGN KEY (zone_id)
        REFERENCES Wasaeq.SERVICE_ZONE(zone_id)
);


-- 7. COURIER_ZONE

CREATE TABLE Wasaeq.COURIER_ZONE (
    courier_user_id INT,
    zone_id INT,

    PRIMARY KEY (courier_user_id, zone_id),

    FOREIGN KEY (courier_user_id)
        REFERENCES Wasaeq.COURIER(user_id),

    FOREIGN KEY (zone_id)
        REFERENCES Wasaeq.SERVICE_ZONE(zone_id)
);


-- 8. GOV_AGENCY

CREATE TABLE Wasaeq.GOV_AGENCY (
    agency_id INT,
    agency_name VARCHAR(100),
    address VARCHAR(200),
    working_hours VARCHAR(100),
    zone_id INT NOT NULL,

    PRIMARY KEY (agency_id),

    FOREIGN KEY (zone_id)
        REFERENCES Wasaeq.SERVICE_ZONE(zone_id)
);


-- 9. DOCUMENT_TYPE

CREATE TABLE Wasaeq.DOCUMENT_TYPE (
    doc_type_id INT,
    name VARCHAR(100) UNIQUE,
    base_fee DECIMAL(10,2),
    description VARCHAR(500),

    PRIMARY KEY (doc_type_id)
);


-- 10. AGENCY_DOCUMENT_TYPE

CREATE TABLE Wasaeq.AGENCY_DOCUMENT_TYPE (
    agency_id INT,
    doc_type_id INT,

    PRIMARY KEY (agency_id, doc_type_id),

    FOREIGN KEY (agency_id)
        REFERENCES Wasaeq.GOV_AGENCY(agency_id),

    FOREIGN KEY (doc_type_id)
        REFERENCES Wasaeq.DOCUMENT_TYPE(doc_type_id)
);


-- 11. DOCUMENT_REQUIREMENT

CREATE TABLE Wasaeq.DOCUMENT_REQUIREMENT (
    doc_type_id INT,
    requirement_no INT,
    description VARCHAR(500),
    is_mandatory BIT,

    PRIMARY KEY (doc_type_id, requirement_no),

    FOREIGN KEY (doc_type_id)
        REFERENCES Wasaeq.DOCUMENT_TYPE(doc_type_id)
);


-- 12. DELIVERY_SPEED_TIER

CREATE TABLE Wasaeq.DELIVERY_SPEED_TIER (
    tier_id INT,
    tier_name VARCHAR(50) UNIQUE,
    max_hours INT,
    extra_fee DECIMAL(10,2),

    PRIMARY KEY (tier_id)
);


-- 13. SERVICE_REQUEST

CREATE TABLE Wasaeq.SERVICE_REQUEST (
    client_user_id INT,
    request_no INT,
    created_at DATETIME,
    current_status VARCHAR(50),
    delivery_street VARCHAR(100),
    delivery_district VARCHAR(100),
    delivery_city VARCHAR(100),
    total_amount DECIMAL(10,2),
    doc_type_id INT NOT NULL,
    tier_id INT NOT NULL,
    agency_id INT,
    courier_user_id INT,
    assigned_at DATETIME,
    dispatched_by_admin_id INT,

    PRIMARY KEY (client_user_id, request_no),

    FOREIGN KEY (client_user_id)
        REFERENCES Wasaeq.CLIENT(user_id),

    FOREIGN KEY (doc_type_id)
        REFERENCES Wasaeq.DOCUMENT_TYPE(doc_type_id),

    FOREIGN KEY (tier_id)
        REFERENCES Wasaeq.DELIVERY_SPEED_TIER(tier_id),

    FOREIGN KEY (agency_id)
        REFERENCES Wasaeq.GOV_AGENCY(agency_id),

    FOREIGN KEY (courier_user_id)
        REFERENCES Wasaeq.COURIER(user_id),

    FOREIGN KEY (dispatched_by_admin_id)
        REFERENCES Wasaeq.ADMIN(user_id)
);


-- 14. ATTACHMENT

CREATE TABLE Wasaeq.ATTACHMENT (
    client_user_id INT,
    request_no INT,
    attachment_no INT,
    file_path VARCHAR(500),
    file_type VARCHAR(50),
    uploaded_at DATETIME,
    verification_status VARCHAR(50),
    doc_type_id INT NOT NULL,
    requirement_no INT NOT NULL,

    PRIMARY KEY (
        client_user_id,
        request_no,
        attachment_no
    ),

    FOREIGN KEY (client_user_id, request_no)
        REFERENCES Wasaeq.SERVICE_REQUEST(
            client_user_id, request_no
        ),

    FOREIGN KEY (doc_type_id, requirement_no)
        REFERENCES Wasaeq.DOCUMENT_REQUIREMENT(
            doc_type_id, requirement_no
        )
);


-- 15. STATUS_LOG

CREATE TABLE Wasaeq.STATUS_LOG (
    client_user_id INT,
    request_no INT,
    log_no INT,
    status_value VARCHAR(50),
    logged_at DATETIME,
    notes VARCHAR(500),
    logged_by_user_id INT,

    PRIMARY KEY (
        client_user_id,
        request_no,
        log_no
    ),

    FOREIGN KEY (client_user_id, request_no)
        REFERENCES Wasaeq.SERVICE_REQUEST(
            client_user_id, request_no
        ),

    FOREIGN KEY (logged_by_user_id)
        REFERENCES Wasaeq.[USER](user_id)
);


-- 16. LEGAL_DELEGATION

CREATE TABLE Wasaeq.LEGAL_DELEGATION (
    delegation_id INT,
    authorization_text VARCHAR(1000),
    signed_at DATETIME,
    courier_user_id INT NOT NULL,
    client_user_id INT NOT NULL,
    request_no INT NOT NULL,

    PRIMARY KEY (delegation_id),

    UNIQUE (client_user_id, request_no),

    FOREIGN KEY (courier_user_id)
        REFERENCES Wasaeq.COURIER(user_id),

    FOREIGN KEY (client_user_id, request_no)
        REFERENCES Wasaeq.SERVICE_REQUEST(
            client_user_id, request_no
        )
);


-- 17. PAYMENT_TRANSACTION

CREATE TABLE Wasaeq.PAYMENT_TRANSACTION (
    transaction_id INT,
    amount DECIMAL(10,2),
    payment_method VARCHAR(50),
    payment_status VARCHAR(50),
    gateway_ref VARCHAR(100),
    paid_at DATETIME,
    client_user_id INT NOT NULL,
    request_no INT NOT NULL,

    PRIMARY KEY (transaction_id),

    FOREIGN KEY (client_user_id, request_no)
        REFERENCES Wasaeq.SERVICE_REQUEST(
            client_user_id, request_no
        )
);


-- 18. FEEDBACK_REVIEW

CREATE TABLE Wasaeq.FEEDBACK_REVIEW (
    review_id INT,
    rating_stars INT,
    comment VARCHAR(500),
    review_date DATETIME,
    client_user_id INT NOT NULL,
    request_no INT NOT NULL,

    PRIMARY KEY (review_id),

    UNIQUE (client_user_id, request_no),

    FOREIGN KEY (client_user_id, request_no)
        REFERENCES Wasaeq.SERVICE_REQUEST(
            client_user_id, request_no
        ),

    CHECK (rating_stars BETWEEN 1 AND 5)
);


-- 19. SUPPORT_TICKET

CREATE TABLE Wasaeq.SUPPORT_TICKET (
    ticket_id INT,
    ticket_type VARCHAR(50),
    subject VARCHAR(100),
    description VARCHAR(500),
    status VARCHAR(50),
    created_at DATETIME,
    resolved_at DATETIME,
    resolution_note VARCHAR(500),
    client_user_id INT NOT NULL,
    request_client_user_id INT,
    request_no INT,
    resolved_by_admin_id INT,

    PRIMARY KEY (ticket_id),

    FOREIGN KEY (client_user_id)
        REFERENCES Wasaeq.CLIENT(user_id),

    FOREIGN KEY (request_client_user_id, request_no)
        REFERENCES Wasaeq.SERVICE_REQUEST(
            client_user_id, request_no
        ),

    FOREIGN KEY (resolved_by_admin_id)
        REFERENCES Wasaeq.ADMIN(user_id),

    CHECK (
        (request_client_user_id IS NULL AND request_no IS NULL)
        OR
        (request_client_user_id IS NOT NULL AND request_no IS NOT NULL)
    )
);

SELECT TABLE_SCHEMA, TABLE_NAME
FROM INFORMATION_SCHEMA.TABLES
WHERE TABLE_SCHEMA = 'Wasaeq'
  AND TABLE_TYPE = 'BASE TABLE'
ORDER BY TABLE_NAME;


-- --------------------------------------------------Sample Data ---------------------------------------------


USE WasaeqExpress;
GO

-- 1. USER 
INSERT INTO Wasaeq.[USER] (user_id, username, full_name, email, password_hash, phone, account_status, created_at)
VALUES (1, 'sara.hassan', 'Sara Hassan', 'sara@mail.com', 'HASH_PLACEHOLDER_1', '01012345678', 'Active', GETDATE());
GO

INSERT INTO Wasaeq.[USER]
    (user_id, username, full_name, email, password_hash, phone, account_status, created_at)
VALUES
    (4, 'courier04', 'Sample Courier 4', 'courier04@example.invalid', 'HASH_PLACEHOLDER_4', NULL, 'Active', '2026-10-01 09:00:00'),
    (5, 'courier05', 'Sample Courier 5', 'courier05@example.invalid', 'HASH_PLACEHOLDER_5', NULL, 'Active', '2026-10-01 09:00:00'),
    (6, 'courier06', 'Sample Courier 6', 'courier06@example.invalid', 'HASH_PLACEHOLDER_6', NULL, 'Active', '2026-10-01 09:00:00'),
    (7, 'courier07', 'Tariq Adel Ibrahim', 'courier07@example.invalid', 'HASH_PLACEHOLDER_7', NULL, 'Active', '2026-10-01 09:00:00'),
    (8, 'courier08', 'Sample Courier 8', 'courier08@example.invalid', 'HASH_PLACEHOLDER_8', NULL, 'Active', '2026-10-01 09:00:00'),
    (9, 'courier09', 'Sample Courier 9', 'courier09@example.invalid', 'HASH_PLACEHOLDER_9', NULL, 'Active', '2026-10-01 09:00:00'),
    (12, 'client12', 'Sample Client 12', 'client12@example.invalid', 'HASH_PLACEHOLDER_12', NULL, 'Active', '2026-10-01 09:00:00'),
    (13, 'client13', 'Sample Client 13', 'client13@example.invalid', 'HASH_PLACEHOLDER_13', NULL, 'Active', '2026-10-01 09:00:00'),
    (14, 'client14', 'Sample Client 14', 'client14@example.invalid', 'HASH_PLACEHOLDER_14', NULL, 'Active', '2026-10-01 09:00:00'),
    (15, 'client15', 'Sample Client 15', 'client15@example.invalid', 'HASH_PLACEHOLDER_15', NULL, 'Active', '2026-10-01 09:00:00'),
    (16, 'client16', 'Sample Client 16', 'client16@example.invalid', 'HASH_PLACEHOLDER_16', NULL, 'Active', '2026-10-01 09:00:00'),
    (17, 'client17', 'Sample Client 17', 'client17@example.invalid', 'HASH_PLACEHOLDER_17', NULL, 'Active', '2026-10-01 09:00:00'),
    (18, 'client18', 'Sample Client 18', 'client18@example.invalid', 'HASH_PLACEHOLDER_18', NULL, 'Active', '2026-10-01 09:00:00'),
    (19, 'client19', 'Sample Client 19', 'client19@example.invalid', 'HASH_PLACEHOLDER_19', NULL, 'Active', '2026-10-01 09:00:00'),
    (20, 'client20', 'Sample Client 20', 'client20@example.invalid', 'HASH_PLACEHOLDER_20', NULL, 'Active', '2026-10-01 09:00:00'),
    (21, 'client21', 'Sample Client 21', 'client21@example.invalid', 'HASH_PLACEHOLDER_21', NULL, 'Active', '2026-10-01 09:00:00'),
    (22, 'client22', 'Sample Client 22', 'client22@example.invalid', 'HASH_PLACEHOLDER_22', NULL, 'Active', '2026-10-01 09:00:00'),
    (23, 'client23', 'Sample Client 23', 'client23@example.invalid', 'HASH_PLACEHOLDER_23', NULL, 'Active', '2026-10-01 09:00:00'),
    (24, 'client24', 'Sample Client 24', 'client24@example.invalid', 'HASH_PLACEHOLDER_24', NULL, 'Active', '2026-10-01 09:00:00'),
    (25, 'client25', 'Sample Client 25', 'client25@example.invalid', 'HASH_PLACEHOLDER_25', NULL, 'Active', '2026-10-01 09:00:00'),
    (26, 'client26', 'Sample Client 26', 'client26@example.invalid', 'HASH_PLACEHOLDER_26', NULL, 'Active', '2026-10-01 09:00:00'),
    (27, 'client27', 'Sample Client 27', 'client27@example.invalid', 'HASH_PLACEHOLDER_27', NULL, 'Active', '2026-10-01 09:00:00'),
    (28, 'client28', 'Sample Client 28', 'client28@example.invalid', 'HASH_PLACEHOLDER_28', NULL, 'Active', '2026-10-01 09:00:00'),
    (29, 'client29', 'Sample Client 29', 'client29@example.invalid', 'HASH_PLACEHOLDER_29', NULL, 'Active', '2026-10-01 09:00:00'),
    (30, 'client30', 'Sample Client 30', 'client30@example.invalid', 'HASH_PLACEHOLDER_30', NULL, 'Active', '2026-10-01 09:00:00'),
    (31, 'client31', 'Sample Client 31', 'client31@example.invalid', 'HASH_PLACEHOLDER_31', NULL, 'Active', '2026-10-01 09:00:00'),
    (41, 'admin41', 'Sample Admin 41', 'admin41@example.invalid', 'HASH_PLACEHOLDER_41', NULL, 'Active', '2026-10-01 09:00:00'),
    (42, 'admin42', 'Sample Admin 42', 'admin42@example.invalid', 'HASH_PLACEHOLDER_42', NULL, 'Active', '2026-10-01 09:00:00'),
    (43, 'admin43', 'Sample Admin 43', 'admin43@example.invalid', 'HASH_PLACEHOLDER_43', NULL, 'Active', '2026-10-01 09:00:00'),
    (44, 'admin44', 'Sample Admin 44', 'admin44@example.invalid', 'HASH_PLACEHOLDER_44', NULL, 'Active', '2026-10-01 09:00:00'),
    (45, 'admin45', 'Sample Admin 45', 'admin45@example.invalid', 'HASH_PLACEHOLDER_45', NULL, 'Active', '2026-10-01 09:00:00'),
    (46, 'admin46', 'Sample Admin 46', 'admin46@example.invalid', 'HASH_PLACEHOLDER_46', NULL, 'Active', '2026-10-01 09:00:00'),
    (47, 'admin47', 'Sample Admin 47', 'admin47@example.invalid', 'HASH_PLACEHOLDER_47', NULL, 'Active', '2026-10-01 09:00:00'),
    (48, 'admin48', 'Sample Admin 48', 'admin48@example.invalid', 'HASH_PLACEHOLDER_48', NULL, 'Active', '2026-10-01 09:00:00'),
    (49, 'admin49', 'Sample Admin 49', 'admin49@example.invalid', 'HASH_PLACEHOLDER_49', NULL, 'Active', '2026-10-01 09:00:00'),
    (50, 'admin50', 'Sample Admin 50', 'admin50@example.invalid', 'HASH_PLACEHOLDER_50', NULL, 'Active', '2026-10-01 09:00:00'),
    (51, 'admin51', 'Sample Admin 51', 'admin51@example.invalid', 'HASH_PLACEHOLDER_51', NULL, 'Active', '2026-10-01 09:00:00'),
    (52, 'admin52', 'Sample Admin 52', 'admin52@example.invalid', 'HASH_PLACEHOLDER_52', NULL, 'Active', '2026-10-01 09:00:00'),
    (53, 'admin53', 'Sample Admin 53', 'admin53@example.invalid', 'HASH_PLACEHOLDER_53', NULL, 'Active', '2026-10-01 09:00:00'),
    (54, 'admin54', 'Sample Admin 54', 'admin54@example.invalid', 'HASH_PLACEHOLDER_54', NULL, 'Active', '2026-10-01 09:00:00'),
    (55, 'admin55', 'Sample Admin 55', 'admin55@example.invalid', 'HASH_PLACEHOLDER_55', NULL, 'Active', '2026-10-01 09:00:00'),
    (56, 'admin56', 'Sample Admin 56', 'admin56@example.invalid', 'HASH_PLACEHOLDER_56', NULL, 'Active', '2026-10-01 09:00:00'),
    (57, 'admin57', 'Sample Admin 57', 'admin57@example.invalid', 'HASH_PLACEHOLDER_57', NULL, 'Active', '2026-10-01 09:00:00'),
    (58, 'admin58', 'Sample Admin 58', 'admin58@example.invalid', 'HASH_PLACEHOLDER_58', NULL, 'Active', '2026-10-01 09:00:00'),
    (59, 'admin59', 'Sample Admin 59', 'admin59@example.invalid', 'HASH_PLACEHOLDER_59', NULL, 'Active', '2026-10-01 09:00:00'),
    (60, 'admin60', 'Sample Admin 60', 'admin60@example.invalid', 'HASH_PLACEHOLDER_60', NULL, 'Active', '2026-10-01 09:00:00'),
    (61, 'courier61', 'Sample Courier 61', 'courier61@example.invalid', 'HASH_PLACEHOLDER_61', NULL, 'Active', '20261001'),
    (62, 'courier62', 'Sample Courier 62', 'courier62@example.invalid', 'HASH_PLACEHOLDER_62', NULL, 'Active', '20261001'),
    (63, 'courier63', 'Sample Courier 63', 'courier63@example.invalid', 'HASH_PLACEHOLDER_63', NULL, 'Active', '20261001'),
    (64, 'courier64', 'Sample Courier 64', 'courier64@example.invalid', 'HASH_PLACEHOLDER_64', NULL, 'Active', '20261001'),
    (65, 'courier65', 'Sample Courier 65', 'courier65@example.invalid', 'HASH_PLACEHOLDER_65', NULL, 'Active', '20261001'),
    (66, 'courier66', 'Sample Courier 66', 'courier66@example.invalid', 'HASH_PLACEHOLDER_66', NULL, 'Active', '20261001'),
    (67, 'courier67', 'Sample Courier 67', 'courier67@example.invalid', 'HASH_PLACEHOLDER_67', NULL, 'Active', '20261001'),
    (68, 'courier68', 'Sample Courier 68', 'courier68@example.invalid', 'HASH_PLACEHOLDER_68', NULL, 'Active', '20261001'),
    (69, 'courier69', 'Sample Courier 69', 'courier69@example.invalid', 'HASH_PLACEHOLDER_69', NULL, 'Active', '20261001'),
    (70, 'courier70', 'Sample Courier 70', 'courier70@example.invalid', 'HASH_PLACEHOLDER_70', NULL, 'Active', '20261001'),
    (71, 'courier71', 'Sample Courier 71', 'courier71@example.invalid', 'HASH_PLACEHOLDER_71', NULL, 'Active', '20261001'),
    (72, 'courier72', 'Sample Courier 72', 'courier72@example.invalid', 'HASH_PLACEHOLDER_72', NULL, 'Active', '20261001'),
    (73, 'courier73', 'Sample Courier 73', 'courier73@example.invalid', 'HASH_PLACEHOLDER_73', NULL, 'Active', '20261001'),
    (74, 'courier74', 'Sample Courier 74', 'courier74@example.invalid', 'HASH_PLACEHOLDER_74', NULL, 'Active', '20261001');
GO

-- 2. CLIENT 
INSERT INTO Wasaeq.CLIENT (user_id, national_id, default_street, default_district, default_city)
VALUES (1, '29901011234567', '12 Tahrir St', 'Dokki', 'Giza');
GO

INSERT INTO Wasaeq.CLIENT
    (user_id, national_id, default_street, default_district, default_city)
VALUES
    (12, 'TESTCLIENT12', '15 Abbas El-Akkad St', 'Heliopolis', 'Cairo'),
    (13, 'TESTCLIENT13', '112 Shehab St', 'Agouza', 'Giza'),
    (14, 'TESTCLIENT14', '60 Qasr El-Nil St', 'Downtown', 'Cairo'),
    (15, 'TESTCLIENT15', '5 Mohamed Farid St', 'Garden City', 'Cairo'),
    (16, 'TESTCLIENT16', '46 Tahrir St', 'Agouza', 'Giza'),
    (17, 'TESTCLIENT17', '11 Talaat Harb St', 'Abdeen', 'Cairo'),
    (18, 'TESTCLIENT18', '40 Tahrir St', 'Mohandessin', 'Giza'),
    (19, 'TESTCLIENT19', '113 Fouad St', 'Smouha', 'Alexandria'),
    (20, 'TESTCLIENT20', '53 Tahrir St', 'Agouza', 'Giza'),
    (21, 'TESTCLIENT21', '18 Gameat El-Dewal St', 'Mohandessin', 'Giza'),
    (22, 'TESTCLIENT22', '27 El-Merghany St', 'Heliopolis', 'Cairo'),
    (23, 'TESTCLIENT23', '120 Fouad St', 'Roushdy', 'Alexandria'),
    (24, 'TESTCLIENT24', '105 Mehwar El-Tameer St', 'Faisal', 'Giza'),
    (25, 'TESTCLIENT25', '115 Makram Ebeid St', 'Nasr City', 'Cairo'),
    (26, 'TESTCLIENT26', '100 Qasr El-Nil St', 'Abdeen', 'Cairo'),
    (27, 'TESTCLIENT27', '26 Talaat Harb St', 'Garden City', 'Cairo'),
    (28, 'TESTCLIENT28', '68 Makram Ebeid St', 'New Cairo', 'Cairo'),
    (29, 'TESTCLIENT29', '79 Syria St', 'Sidi Gaber', 'Alexandria'),
    (30, 'TESTCLIENT30', '117 Syria St', 'Roushdy', 'Alexandria'),
    (31, 'TESTCLIENT31', '105 Makram Ebeid St', 'New Cairo', 'Cairo');
GO

-- 3. ADMIN 
INSERT INTO Wasaeq.ADMIN
    (user_id, department, privilege_level)
VALUES
    (41, 'System Administration', 'Super Admin'),
    (42, 'System Administration', 'Admin'),
    (43, 'User Management', 'Admin'),
    (44, 'User Management', 'Admin'),
    (45, 'Account Verification', 'Admin'),
    (46, 'Account Verification', 'Admin'),
    (47, 'Request Management', 'Admin'),
    (48, 'Request Management', 'Admin'),
    (49, 'Courier Dispatch', 'Admin'),
    (50, 'Courier Dispatch', 'Admin'),
    (51, 'Document Management', 'Admin'),
    (52, 'Document Management', 'Admin'),
    (53, 'Government Agencies', 'Admin'),
    (54, 'Service Zones', 'Admin'),
    (55, 'Customer Support', 'Admin'),
    (56, 'Customer Support', 'Admin'),
    (57, 'Payments and Refunds', 'Admin'),
    (58, 'Payments and Refunds', 'Admin'),
    (59, 'Analytics and Reporting', 'Admin'),
    (60, 'Operations Management', 'Admin');
GO

-- 4. SERVICE_ZONE 
INSERT INTO Wasaeq.SERVICE_ZONE
    (zone_id, zone_name, city)
VALUES
    (1, 'Cairo East', 'Cairo'),
    (2, 'Cairo West', 'Cairo'),
    (3, 'Giza Central', 'Giza'),
    (5, 'Alexandria', 'Alexandria'),
    (4, 'New Cairo', 'Cairo');
GO

-- 5. SERVICE_ZONE_DISTRICT 
INSERT INTO Wasaeq.SERVICE_ZONE_DISTRICT
    (zone_id, district)
VALUES
    (1, 'Nasr City'),
    (1, 'Heliopolis'),
    (4, 'New Cairo'),
    (2, 'Mohandessin'),
    (2, 'Zamalek'),
    (3, 'Dokki'),
    (3, 'Haram'),
    (5, 'Smouha'),
    (5, 'Sidi Gaber'),
    (4, 'Fifth Settlement'),
    (2, 'Downtown'),
    (2, 'Garden City'),
    (2, 'Abdeen'),
    (3, 'Agouza'),
    (3, 'Mohandessin'),
    (3, 'Faisal'),
    (5, 'Roushdy');
GO

-- 6. COURIER 
INSERT INTO Wasaeq.COURIER (user_id, vehicle_type, duty_status, rating) VALUES
(6, 'Motorcycle', 'Online',  4.50),
(7, 'Car',        'Online',  4.20),
(8, 'Motorcycle', 'Offline', 3.80),
(9, 'Bicycle',    'Online',  5.00),
(61, 'Motorcycle', 'Online', 5.00),
(62, 'Car', 'Online', 4.00),
(63, 'Motorcycle', 'Online', 5.00),
(64, 'Car', 'Offline', 4.00),
(65, 'Motorcycle', 'Online', 5.00),
(66, 'Car', 'Online', 3.00),
(67, 'Motorcycle', 'Offline', 4.00),
(68, 'Car', 'Online', 5.00),
(69, 'Bicycle', 'Online', NULL),
(70, 'Motorcycle', 'Offline', NULL),
(71, 'Car', 'Online', NULL),
(72, 'Motorcycle', 'Online', NULL),
(73, 'Car', 'Offline', NULL),
(74, 'Motorcycle', 'Online', NULL);
GO
-- Supplemental rows required for integration.
INSERT INTO Wasaeq.COURIER
    (user_id, vehicle_type, duty_status, rating)
VALUES
    (4, 'Motorcycle', 'Online', NULL),
    (5, 'Car', 'Online', NULL);
GO

-- 7. COURIER_ZONE 
INSERT INTO Wasaeq.COURIER_ZONE
    (courier_user_id, zone_id)
VALUES
    (6, 1),
    (6, 2),
    (7, 2),
    (7, 3),
    (8, 3),
    (9, 5),
    (4, 1),
    (5, 1),
    (4, 2),
    (6, 3),
    (8, 5),
    (61, 1),
    (62, 3),
    (63, 2),
    (64, 2),
    (65, 3),
    (66, 2),
    (67, 3),
    (68, 5),
    (69, 1),
    (70, 2),
    (71, 3),
    (72, 4),
    (73, 5),
    (74, 4);
GO

-- 8. DOCUMENT_TYPE 
INSERT INTO Wasaeq.DOCUMENT_TYPE
    (doc_type_id, name, base_fee, description)
VALUES
    (1, 'Birth Certificate', 100, 'Official computerized birth certificate'),
    (2, 'Death Certificate', 100, 'Official certificate confirming a registered death'),
    (3, 'Family Record', 150, 'Official record containing family information'),
    (4, 'Individual Civil Record', 120, 'Official individual civil registration record'),
    (5, 'Marriage Certificate', 150, 'Official copy of a registered marriage certificate'),
    (6, 'Divorce Certificate', 150, 'Official copy of a registered divorce certificate'),
    (7, 'National ID Replacement', 200, 'Replacement request for a lost or damaged national ID'),
    (8, 'Criminal Record Certificate', 200, 'Official certificate of criminal record information'),
    (9, 'General Power of Attorney', 300, 'Legal authorization granting general representation'),
    (10, 'Special Power of Attorney', 250, 'Legal authorization for specific transactions'),
    (11, 'Signature Authentication', 150, 'Official authentication of a signature'),
    (12, 'Legal Attestation', 250, 'Official authentication of legal documents'),
    (13, 'Graduation Certificate', 180, 'Official certificate confirming graduation'),
    (14, 'Academic Transcript', 200, 'Official record of academic courses and grades'),
    (15, 'Enrollment Certificate', 100, 'Official certificate confirming student enrollment'),
    (16, 'School Completion Certificate', 120, 'Official certificate confirming completion of school'),
    (17, 'Vehicle License Extract', 180, 'Official extract of vehicle registration information'),
    (18, 'Driving License Extract', 150, 'Official extract of driving license information'),
    (19, 'Traffic Violation Clearance', 120, 'Certificate confirming traffic violation clearance'),
    (20, 'Vehicle Ownership Certificate', 250, 'Official certificate confirming vehicle ownership');
GO

-- 9. DOCUMENT_REQUIREMENT .
INSERT INTO Wasaeq.DOCUMENT_REQUIREMENT (doc_type_id, requirement_no, description, is_mandatory)
VALUES (1, 1, 'National ID scan', 1), (1, 2, 'Parents'' ID copy', 0);
GO

INSERT INTO Wasaeq.DOCUMENT_REQUIREMENT
    (doc_type_id, requirement_no, description, is_mandatory)
VALUES
    (2, 1, 'Applicant identification', 1),
    (2, 2, 'Proof of registered death', 1),
    (3, 1, 'Applicant identification', 1),
    (3, 2, 'Family supporting documents', 1),
    (5, 1, 'Marriage record or identification', 1),
    (6, 1, 'Divorce record or identification', 1),
    (8, 1, 'Applicant identification', 1),
    (8, 2, 'Supporting application form', 1),
    (12, 1, 'Document to be attested', 1),
    (12, 2, 'Applicant identification', 1),
    (4, 1, 'National ID copy', 1),
    (7, 1, 'Previous national ID or loss report', 1),
    (9, 1, 'National ID of the person granting authorization', 1),
    (10, 1, 'Details of the authorized representative', 1),
    (11, 1, 'Original document requiring authentication', 1),
    (13, 1, 'University identification or graduation record', 1),
    (14, 1, 'Student identification document', 1),
    (15, 1, 'Proof of current enrollment', 1);
GO

-- 10. DELIVERY_SPEED_TIER 
INSERT INTO Wasaeq.DELIVERY_SPEED_TIER (tier_id, tier_name, max_hours, extra_fee) VALUES
(1, 'Standard',         72,   0.00),
(2, 'Express',          24, 100.00),
(3, 'Express Same-Day',  8, 200.00),
(4, 'Economy',         120,   0.00),
(5, 'Priority',         48,  60.00);
GO

-- 11. GOV_AGENCY 
INSERT INTO Wasaeq.GOV_AGENCY
    (agency_id, agency_name, address, working_hours, zone_id)
VALUES
    (1, 'Nasr City Civil Registry', 'Nasr City, Cairo', '08:00 AM - 03:00 PM', 1),
    (2, 'Heliopolis Civil Registry', 'Heliopolis, Cairo', '08:00 AM - 03:00 PM', 1),
    (3, 'Downtown Civil Registry', 'Downtown, Cairo', '08:00 AM - 03:00 PM', 2),
    (4, 'Dokki Civil Registry', 'Dokki, Giza', '08:00 AM - 03:00 PM', 3),
    (5, 'Alexandria Civil Registry', 'Smouha, Alexandria', '08:00 AM - 03:00 PM', 5),
    (6, 'Nasr City Notary Office', 'Nasr City, Cairo', '09:00 AM - 03:00 PM', 1),
    (7, 'Downtown Notary Office', 'Downtown, Cairo', '09:00 AM - 03:00 PM', 2),
    (8, 'Giza Notary Office', 'Mohandessin, Giza', '09:00 AM - 03:00 PM', 3),
    (9, 'New Cairo Legal Attestation Office', 'Fifth Settlement, New Cairo', '09:00 AM - 04:00 PM', 4),
    (10, 'Cairo Education Services Office', 'Downtown, Cairo', '08:00 AM - 02:00 PM', 2),
    (11, 'Giza Education Services Office', 'Dokki, Giza', '08:00 AM - 02:00 PM', 3),
    (12, 'New Cairo Academic Records Office', 'Fifth Settlement, New Cairo', '09:00 AM - 03:00 PM', 4),
    (13, 'Alexandria Education Services Office', 'Smouha, Alexandria', '08:00 AM - 02:00 PM', 5),
    (14, 'Nasr City Criminal Records Office', 'Nasr City, Cairo', '08:00 AM - 03:00 PM', 1),
    (15, 'Giza Criminal Records Office', 'Giza Square, Giza', '08:00 AM - 03:00 PM', 3),
    (16, 'Alexandria Criminal Records Office', 'Sidi Gaber, Alexandria', '08:00 AM - 03:00 PM', 5),
    (17, 'Heliopolis Traffic Department', 'Heliopolis, Cairo', '08:00 AM - 04:00 PM', 1),
    (18, 'Giza Traffic Department', 'Faisal, Giza', '08:00 AM - 04:00 PM', 3),
    (19, 'New Cairo Traffic Department', 'Fifth Settlement, New Cairo', '08:00 AM - 04:00 PM', 4),
    (20, 'Alexandria Traffic Department', 'Smouha, Alexandria', '08:00 AM - 04:00 PM', 5),
    (21, 'Alexandria Legal Attestation Office', 'Smouha, Alexandria', '09:00 AM - 03:00 PM', 5);
GO

-- 12. AGENCY_DOCUMENT_TYPE 
INSERT INTO Wasaeq.AGENCY_DOCUMENT_TYPE
    (agency_id, doc_type_id)
VALUES
    (1, 1),
    (1, 2),
    (1, 3),
    (1, 4),
    (2, 1),
    (2, 2),
    (2, 5),
    (2, 6),
    (3, 1),
    (3, 3),
    (3, 4),
    (3, 7),
    (4, 1),
    (4, 3),
    (4, 5),
    (4, 7),
    (5, 1),
    (5, 2),
    (5, 6),
    (5, 7),
    (6, 9),
    (6, 10),
    (6, 12),
    (7, 9),
    (7, 10),
    (7, 11),
    (8, 9),
    (8, 10),
    (8, 11),
    (9, 11),
    (9, 12),
    (10, 15),
    (10, 16),
    (11, 15),
    (11, 16),
    (12, 13),
    (12, 14),
    (13, 15),
    (13, 16),
    (14, 8),
    (15, 8),
    (16, 8),
    (17, 17),
    (17, 19),
    (18, 18),
    (18, 20),
    (19, 17),
    (19, 19),
    (20, 18),
    (20, 20),
    (4, 2),
    (4, 6),
    (5, 3),
    (5, 5),
    (8, 12),
    (7, 12),
    (21, 12),
    (3, 5);
GO

-- 13. SERVICE_REQUEST 
INSERT INTO Wasaeq.SERVICE_REQUEST
    (client_user_id, request_no, created_at, current_status, delivery_street, delivery_district, delivery_city, total_amount, doc_type_id, tier_id, agency_id, courier_user_id, assigned_at, dispatched_by_admin_id)
VALUES
    (12, 1, '2026-10-30 10:10:00', 'Cancelled', '15 Abbas El-Akkad St', 'Heliopolis', 'Cairo', 100.00, 2, 1, 2, 4, '2026-10-30 10:59:00', NULL),
    (12, 2, '2026-11-24 10:40:00', 'Delivered', '99 El-Merghany St', 'Nasr City', 'Cairo', 300.00, 1, 3, 1, 5, '2026-11-24 11:36:00', 43),
    (13, 1, '2026-10-30 17:10:00', 'Delivered', '112 Shehab St', 'Agouza', 'Giza', 350.00, 12, 2, 8, 7, '2026-10-30 19:13:00', NULL),
    (14, 1, '2026-12-07 16:15:00', 'At Registry Office', '60 Qasr El-Nil St', 'Downtown', 'Cairo', 200.00, 1, 2, 3, 4, '2026-12-07 18:34:00', NULL),
    (15, 1, '2026-11-22 13:10:00', 'Delivered', '5 Mohamed Farid St', 'Garden City', 'Cairo', 100.00, 1, 1, 3, 4, '2026-11-22 14:17:00', NULL),
    (15, 2, '2026-12-06 12:15:00', 'Out for Delivery', '99 Shehab St', 'Agouza', 'Giza', 200.00, 2, 2, 4, 7, '2026-12-06 13:26:00', NULL),
    (15, 3, '2026-12-08 15:40:00', 'Submitted', '28 South Teseen St', 'Heliopolis', 'Cairo', 150.00, 5, 1, 2, NULL, NULL, NULL),
    (16, 1, '2026-12-07 08:15:00', 'Attachments Verified', '46 Tahrir St', 'Agouza', 'Giza', 100.00, 1, 1, 4, 6, '2026-12-07 09:46:00', NULL),
    (17, 1, '2026-11-27 16:00:00', 'Cancelled', '11 Talaat Harb St', 'Abdeen', 'Cairo', 150.00, 5, 1, 3, 4, '2026-11-27 17:34:00', NULL),
    (18, 1, '2026-12-06 11:20:00', 'Out for Delivery', '40 Tahrir St', 'Mohandessin', 'Giza', 250.00, 12, 1, 8, 6, '2026-12-06 13:48:00', 42),
    (18, 2, '2026-12-07 09:30:00', 'Document Issued', '84 Fouad St', 'Roushdy', 'Alexandria', 350.00, 12, 2, 21, 8, '2026-12-07 10:59:00', NULL),
    (18, 3, '2026-12-08 14:10:00', 'Submitted', '46 Mohamed Farid St', 'Downtown', 'Cairo', 100.00, 1, 1, 3, NULL, NULL, NULL),
    (19, 1, '2026-12-06 22:45:00', 'Document Issued', '113 Fouad St', 'Smouha', 'Alexandria', 350.00, 5, 3, 5, 8, '2026-12-06 23:36:00', NULL),
    (20, 1, '2026-12-08 09:15:00', 'Submitted', '53 Tahrir St', 'Agouza', 'Giza', 250.00, 3, 2, 4, NULL, NULL, NULL),
    (21, 1, '2026-12-07 22:40:00', 'Submitted', '18 Gameat El-Dewal St', 'Mohandessin', 'Giza', 150.00, 6, 1, 4, NULL, NULL, NULL),
    (22, 1, '2026-11-22 16:40:00', 'Delivered', '27 El-Merghany St', 'Heliopolis', 'Cairo', 150.00, 3, 1, 1, 5, '2026-11-22 18:27:00', NULL),
    (22, 2, '2026-12-06 19:00:00', 'At Registry Office', '51 Mohamed Farid St', 'Abdeen', 'Cairo', 100.00, 1, 1, 3, 4, '2026-12-06 19:44:00', 43),
    (23, 1, '2026-11-19 18:15:00', 'Delivered', '120 Fouad St', 'Roushdy', 'Alexandria', 200.00, 8, 1, 16, 8, '2026-11-19 20:04:00', NULL),
    (23, 2, '2026-12-07 11:00:00', 'Courier Assigned', '30 Qasr El-Nil St', 'Garden City', 'Cairo', 100.00, 1, 1, 3, 4, '2026-12-07 13:12:00', 42),
    (24, 1, '2026-12-04 10:50:00', 'Delivered', '105 Mehwar El-Tameer St', 'Faisal', 'Giza', 200.00, 8, 1, 15, 7, '2026-12-04 13:05:00', 42),
    (25, 1, '2026-11-06 13:30:00', 'Delivered', '115 Makram Ebeid St', 'Nasr City', 'Cairo', 100.00, 1, 1, 1, 4, '2026-11-06 14:52:00', 43),
    (26, 1, '2026-10-31 14:15:00', 'Cancelled', '100 Qasr El-Nil St', 'Abdeen', 'Cairo', 250.00, 12, 1, 7, 4, '2026-10-31 15:48:00', NULL),
    (26, 2, '2026-11-14 15:10:00', 'Delivered', '116 Syria St', 'Sidi Gaber', 'Alexandria', 250.00, 12, 1, 21, 8, '2026-11-14 17:15:00', 43),
    (27, 1, '2026-11-10 15:00:00', 'Delivered', '26 Talaat Harb St', 'Garden City', 'Cairo', 100.00, 1, 1, 3, 4, '2026-11-10 16:52:00', NULL),
    (27, 2, '2026-12-04 13:20:00', 'Delivered', '14 Gameat El-Dewal St', 'Agouza', 'Giza', 350.00, 12, 2, 8, 6, '2026-12-04 14:52:00', 42),
    (28, 1, '2026-11-08 15:30:00', 'Delivered', '68 Makram Ebeid St', 'New Cairo', 'Cairo', 300.00, 8, 2, 14, 4, '2026-11-08 17:17:00', NULL),
    (28, 2, '2026-12-06 09:45:00', 'Attachments Verified', '32 South Teseen St', 'Heliopolis', 'Cairo', 250.00, 5, 2, 2, 5, '2026-12-06 12:00:00', 43),
    (29, 1, '2026-12-07 18:45:00', 'Out for Delivery', '79 Syria St', 'Sidi Gaber', 'Alexandria', 250.00, 12, 1, 21, 8, '2026-12-07 21:03:00', 43),
    (30, 1, '2026-12-07 14:50:00', 'Courier Assigned', '117 Syria St', 'Roushdy', 'Alexandria', 150.00, 3, 1, 5, 8, '2026-12-07 16:59:00', 42),
    (31, 1, '2026-11-16 18:00:00', 'Delivered', '105 Makram Ebeid St', 'New Cairo', 'Cairo', 200.00, 2, 2, 2, 5, '2026-11-16 20:16:00', 43),
    (12, 10, '20261201 09:00:00', 'Delivered', '15 Abbas El-Akkad St', 'Heliopolis', 'Cairo', 100.00, 1, 1, 2, 61, '20261201 10:00:00', 41),
    (13, 10, '20261201 09:00:00', 'Delivered','112 Shehab St', 'Agouza', 'Giza',100.00, 1, 1, 4, 62, '20261201 10:00:00', 42),
    (14, 10, '20261201 09:00:00', 'Delivered','60 Qasr El-Nil St', 'Downtown', 'Cairo',100.00, 1, 1, 3, 63, '20261201 10:00:00', 43),
    (15, 10, '20261201 09:00:00', 'Delivered','5 Mohamed Farid St', 'Garden City', 'Cairo',100.00, 1, 1, 3, 64, '20261201 10:00:00', 41),
    (16, 10, '20261201 09:00:00', 'Delivered','46 Tahrir St', 'Agouza', 'Giza',100.00, 1, 1, 4, 65, '20261201 10:00:00', 42),
    (17, 10, '20261201 09:00:00', 'Delivered','11 Talaat Harb St', 'Abdeen', 'Cairo',100.00, 1, 1, 3, 66, '20261201 10:00:00', 43),
    (18, 10, '20261201 09:00:00', 'Delivered','40 Tahrir St', 'Mohandessin', 'Giza',100.00, 1, 1, 4, 67, '20261201 10:00:00', 41),
    (19, 10, '20261201 09:00:00', 'Delivered','113 Fouad St', 'Smouha', 'Alexandria',100.00, 1, 1, 5, 68, '20261201 10:00:00', 42);

GO

-- 14. ATTACHMENT 
INSERT INTO Wasaeq.ATTACHMENT
    (client_user_id, request_no, attachment_no, file_path, file_type, uploaded_at, verification_status, doc_type_id, requirement_no)
VALUES
    (12, 1, 1, 'uploads/R012-01/attachment_1.pdf', 'PDF', '2026-10-30 09:58:00', 'Verified', 2, 1),
    (12, 1, 2, 'uploads/R012-01/attachment_2.jpg', 'JPG', '2026-10-30 09:59:00', 'Verified', 2, 2),
    (12, 2, 1, 'uploads/R012-02/attachment_1.pdf', 'PDF', '2026-11-24 10:37:00', 'Verified', 1, 1),
    (12, 2, 2, 'uploads/R012-02/attachment_2.pdf', 'PDF', '2026-11-24 10:32:00', 'Verified', 1, 2),
    (13, 1, 1, 'uploads/R013-01/attachment_1.pdf', 'PDF', '2026-10-30 17:00:00', 'Verified', 12, 1),
    (13, 1, 2, 'uploads/R013-01/attachment_2.pdf', 'PDF', '2026-10-30 17:05:00', 'Verified', 12, 2),
    (14, 1, 1, 'uploads/R014-01/attachment_1.jpg', 'JPG', '2026-12-07 16:03:00', 'Verified', 1, 1),
    (14, 1, 2, 'uploads/R014-01/attachment_2.jpg', 'JPG', '2026-12-07 16:00:00', 'Verified', 1, 2),
    (15, 1, 1, 'uploads/R015-01/attachment_1.png', 'PNG', '2026-11-22 13:04:00', 'Verified', 1, 1),
    (15, 1, 2, 'uploads/R015-01/attachment_2.pdf', 'PDF', '2026-11-22 13:07:00', 'Verified', 1, 2),
    (15, 2, 1, 'uploads/R015-02/attachment_1.pdf', 'PDF', '2026-12-06 12:12:00', 'Verified', 2, 1),
    (15, 2, 2, 'uploads/R015-02/attachment_2.pdf', 'PDF', '2026-12-06 12:04:00', 'Verified', 2, 2),
    (15, 3, 1, 'uploads/R015-03/attachment_1.pdf', 'PDF', '2026-12-08 15:33:00', 'Pending', 5, 1),
    (16, 1, 1, 'uploads/R016-01/attachment_1.pdf', 'PDF', '2026-12-07 08:00:00', 'Verified', 1, 1),
    (17, 1, 1, 'uploads/R017-01/attachment_1.png', 'PNG', '2026-11-27 15:56:00', 'Verified', 5, 1),
    (18, 1, 1, 'uploads/R018-01/attachment_1.png', 'PNG', '2026-12-06 11:09:00', 'Verified', 12, 1),
    (18, 1, 2, 'uploads/R018-01/attachment_2.pdf', 'PDF', '2026-12-06 11:09:00', 'Verified', 12, 2),
    (18, 2, 1, 'uploads/R018-02/attachment_1.png', 'PNG', '2026-12-07 09:22:00', 'Verified', 12, 1),
    (18, 2, 2, 'uploads/R018-02/attachment_2.png', 'PNG', '2026-12-07 09:17:00', 'Verified', 12, 2),
    (18, 3, 1, 'uploads/R018-03/attachment_1.jpg', 'JPG', '2026-12-08 13:55:00', 'Pending', 1, 1),
    (18, 3, 2, 'uploads/R018-03/attachment_2.png', 'PNG', '2026-12-08 13:55:00', 'Pending', 1, 2),
    (19, 1, 1, 'uploads/R019-01/attachment_1.pdf', 'PDF', '2026-12-06 22:40:00', 'Verified', 5, 1),
    (20, 1, 1, 'uploads/R020-01/attachment_1.png', 'PNG', '2026-12-08 09:00:00', 'Pending', 3, 1),
    (20, 1, 2, 'uploads/R020-01/attachment_2.pdf', 'PDF', '2026-12-08 09:00:00', 'Pending', 3, 2),
    (21, 1, 1, 'uploads/R021-01/attachment_1.pdf', 'PDF', '2026-12-07 22:35:00', 'Pending', 6, 1),
    (22, 1, 1, 'uploads/R022-01/attachment_1.png', 'PNG', '2026-11-22 16:32:00', 'Verified', 3, 1),
    (22, 1, 2, 'uploads/R022-01/attachment_2.pdf', 'PDF', '2026-11-22 16:34:00', 'Verified', 3, 2),
    (22, 2, 1, 'uploads/R022-02/attachment_1.png', 'PNG', '2026-12-06 18:52:00', 'Verified', 1, 1),
    (23, 1, 1, 'uploads/R023-01/attachment_1.jpg', 'JPG', '2026-11-19 18:00:00', 'Verified', 8, 1),
    (23, 1, 2, 'uploads/R023-01/attachment_2.jpg', 'JPG', '2026-11-19 18:12:00', 'Verified', 8, 2),
    (23, 2, 1, 'uploads/R023-02/attachment_1.pdf', 'PDF', '2026-12-07 10:56:00', 'Rejected', 1, 1),
    (24, 1, 1, 'uploads/R024-01/attachment_1.png', 'PNG', '2026-12-04 10:42:00', 'Verified', 8, 1),
    (24, 1, 2, 'uploads/R024-01/attachment_2.jpg', 'JPG', '2026-12-04 10:42:00', 'Verified', 8, 2),
    (25, 1, 1, 'uploads/R025-01/attachment_1.png', 'PNG', '2026-11-06 13:16:00', 'Verified', 1, 1),
    (26, 1, 1, 'uploads/R026-01/attachment_1.pdf', 'PDF', '2026-10-31 14:07:00', 'Verified', 12, 1),
    (26, 1, 2, 'uploads/R026-01/attachment_2.jpg', 'JPG', '2026-10-31 14:03:00', 'Verified', 12, 2),
    (26, 2, 1, 'uploads/R026-02/attachment_1.pdf', 'PDF', '2026-11-14 15:00:00', 'Verified', 12, 1),
    (26, 2, 2, 'uploads/R026-02/attachment_2.png', 'PNG', '2026-11-14 14:55:00', 'Verified', 12, 2),
    (27, 1, 1, 'uploads/R027-01/attachment_1.png', 'PNG', '2026-11-10 14:56:00', 'Verified', 1, 1),
    (27, 1, 2, 'uploads/R027-01/attachment_2.pdf', 'PDF', '2026-11-10 14:54:00', 'Verified', 1, 2),
    (27, 2, 1, 'uploads/R027-02/attachment_1.pdf', 'PDF', '2026-12-04 13:17:00', 'Verified', 12, 1),
    (27, 2, 2, 'uploads/R027-02/attachment_2.jpg', 'JPG', '2026-12-04 13:10:00', 'Verified', 12, 2),
    (28, 1, 1, 'uploads/R028-01/attachment_1.pdf', 'PDF', '2026-11-08 15:18:00', 'Verified', 8, 1),
    (28, 1, 2, 'uploads/R028-01/attachment_2.pdf', 'PDF', '2026-11-08 15:22:00', 'Verified', 8, 2),
    (28, 2, 1, 'uploads/R028-02/attachment_1.pdf', 'PDF', '2026-12-06 09:42:00', 'Verified', 5, 1),
    (29, 1, 1, 'uploads/R029-01/attachment_1.pdf', 'PDF', '2026-12-07 18:36:00', 'Verified', 12, 1),
    (29, 1, 2, 'uploads/R029-01/attachment_2.pdf', 'PDF', '2026-12-07 18:33:00', 'Verified', 12, 2),
    (30, 1, 1, 'uploads/R030-01/attachment_1.pdf', 'PDF', '2026-12-07 14:46:00', 'Pending', 3, 1),
    (30, 1, 2, 'uploads/R030-01/attachment_2.jpg', 'JPG', '2026-12-07 14:45:00', 'Pending', 3, 2),
    (31, 1, 1, 'uploads/R031-01/attachment_1.png', 'PNG', '2026-11-16 17:47:00', 'Verified', 2, 1),
    (31, 1, 2, 'uploads/R031-01/attachment_2.pdf', 'PDF', '2026-11-16 17:46:00', 'Verified', 2, 2),
    (12, 10, 1, 'uploads/R012-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1),
    (13, 10, 1, 'uploads/R013-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1),
    (14, 10, 1, 'uploads/R014-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1),
    (15, 10, 1, 'uploads/R015-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1),
    (16, 10, 1, 'uploads/R016-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1),
    (17, 10, 1, 'uploads/R017-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1),
    (18, 10, 1, 'uploads/R018-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1),
    (19, 10, 1, 'uploads/R019-10/id.pdf', 'PDF', '20261201 09:00:00', 'Verified', 1, 1);
GO

-- 15. STATUS_LOG 
INSERT INTO Wasaeq.STATUS_LOG
    (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id)
VALUES
    (12, 1, 1, 'Submitted', '2026-10-30 10:10:00', 'Request submitted and paid online.', 12),
    (12, 1, 2, 'Courier Assigned', '2026-10-30 10:59:00', 'Task accepted by the courier.', 4),
    (12, 1, 3, 'Attachments Verified', '2026-10-30 14:00:00', 'All attachments checked against the requirements.', 4),
    (12, 1, 4, 'Cancelled', '2026-10-30 15:24:00', 'Cancelled by the client. Reason: No longer needed', 12),
    (12, 2, 1, 'Submitted', '2026-11-24 10:40:00', 'Request submitted and paid online.', 12),
    (12, 2, 2, 'Courier Assigned', '2026-11-24 11:36:00', 'Dispatched by admin. ', 43),
    (12, 2, 3, 'Attachments Verified', '2026-11-24 15:00:00', 'All attachments checked against the requirements.', 5),
    (12, 2, 4, 'At Registry Office', '2026-11-24 17:09:00', 'File submitted at the registry office.', 5),
    (12, 2, 5, 'Document Issued', '2026-11-24 20:49:00', 'Document issued and collected from the agency.', 5),
    (12, 2, 6, 'Out for Delivery', '2026-11-25 00:00:00', 'On the way to the client.', 5),
    (12, 2, 7, 'Delivered', '2026-11-25 01:14:00', 'Delivered and signed by the client.', 5),
    (13, 1, 1, 'Submitted', '2026-10-30 17:10:00', 'Request submitted and paid online.', 13),
    (13, 1, 2, 'Courier Assigned', '2026-10-30 19:13:00', 'Task accepted by the courier.', 7),
    (13, 1, 3, 'Attachments Verified', '2026-10-30 22:30:00', 'All attachments checked against the requirements.', 7),
    (13, 1, 4, 'At Registry Office', '2026-10-31 03:16:00', 'File submitted at the registry office.', 7),
    (13, 1, 5, 'Document Issued', '2026-10-31 06:34:00', 'Document issued and collected from the agency.', 7),
    (13, 1, 6, 'Out for Delivery', '2026-10-31 10:08:00', 'On the way to the client.', 7),
    (13, 1, 7, 'Delivered', '2026-10-31 11:12:00', 'Delivered and signed by the client.', 7),
    (14, 1, 1, 'Submitted', '2026-12-07 16:15:00', 'Request submitted and paid online.', 14),
    (14, 1, 2, 'Courier Assigned', '2026-12-07 18:34:00', 'Task accepted by the courier.', 4),
    (14, 1, 3, 'Attachments Verified', '2026-12-07 20:11:00', 'All attachments checked against the requirements.', 4),
    (14, 1, 4, 'At Registry Office', '2026-12-07 22:34:00', 'File submitted at the registry office.', 4),
    (15, 1, 1, 'Submitted', '2026-11-22 13:10:00', 'Request submitted and paid online.', 15),
    (15, 1, 2, 'Courier Assigned', '2026-11-22 14:17:00', 'Task accepted by the courier.', 4),
    (15, 1, 3, 'Attachments Verified', '2026-11-22 17:10:00', 'All attachments checked against the requirements.', 4),
    (15, 1, 4, 'At Registry Office', '2026-11-22 21:10:00', 'File submitted at the registry office.', 4),
    (15, 1, 5, 'Document Issued', '2026-11-22 23:56:00', 'Document issued and collected from the agency.', 4),
    (15, 1, 6, 'Out for Delivery', '2026-11-23 03:36:00', 'On the way to the client.', 4),
    (15, 1, 7, 'Delivered', '2026-11-23 07:24:00', 'Delivered and signed by the client.', 4),
    (15, 2, 1, 'Submitted', '2026-12-06 12:15:00', 'Request submitted and paid online.', 15),
    (15, 2, 2, 'Courier Assigned', '2026-12-06 13:26:00', 'Task accepted by the courier.', 7),
    (15, 2, 3, 'Attachments Verified', '2026-12-06 16:33:00', 'All attachments checked against the requirements.', 7),
    (15, 2, 4, 'At Registry Office', '2026-12-06 18:09:00', 'File submitted at the registry office.', 7),
    (15, 2, 5, 'Document Issued', '2026-12-06 20:00:00', 'Document issued and collected from the agency.', 7),
    (15, 2, 6, 'Out for Delivery', '2026-12-06 21:43:00', 'On the way to the client.', 7),
    (15, 3, 1, 'Submitted', '2026-12-08 15:40:00', 'Request submitted and paid online.', 15),
    (16, 1, 1, 'Submitted', '2026-12-07 08:15:00', 'Request submitted and paid online.', 16),
    (16, 1, 2, 'Courier Assigned', '2026-12-07 09:46:00', 'Task accepted by the courier.', 6),
    (16, 1, 3, 'Attachments Verified', '2026-12-07 14:01:00', 'All attachments checked against the requirements.', 6),
    (17, 1, 1, 'Submitted', '2026-11-27 16:00:00', 'Request submitted and paid online.', 17),
    (17, 1, 2, 'Courier Assigned', '2026-11-27 17:34:00', 'Task accepted by the courier.', 4),
    (17, 1, 3, 'Attachments Verified', '2026-11-27 18:44:00', 'All attachments checked against the requirements.', 4),
    (17, 1, 4, 'Cancelled', '2026-11-27 21:09:00', 'Cancelled by the client. Reason: No longer needed', 17),
    (18, 1, 1, 'Submitted', '2026-12-06 11:20:00', 'Request submitted and paid online.', 18),
    (18, 1, 2, 'Courier Assigned', '2026-12-06 13:48:00', 'Dispatched by admin. ', 42),
    (18, 1, 3, 'Attachments Verified', '2026-12-06 18:40:00', 'All attachments checked against the requirements.', 6),
    (18, 1, 4, 'At Registry Office', '2026-12-06 19:41:00', 'File submitted at the registry office.', 6),
    (18, 1, 5, 'Document Issued', '2026-12-06 23:37:00', 'Document issued and collected from the agency.', 6),
    (18, 1, 6, 'Out for Delivery', '2026-12-07 03:53:00', 'On the way to the client.', 6),
    (18, 2, 1, 'Submitted', '2026-12-07 09:30:00', 'Request submitted and paid online.', 18),
    (18, 2, 2, 'Courier Assigned', '2026-12-07 10:59:00', 'Task accepted by the courier.', 8),
    (18, 2, 3, 'Attachments Verified', '2026-12-07 11:59:00', 'All attachments checked against the requirements.', 8),
    (18, 2, 4, 'At Registry Office', '2026-12-07 15:48:00', 'File submitted at the registry office.', 8),
    (18, 2, 5, 'Document Issued', '2026-12-07 19:23:00', 'Document issued and collected from the agency.', 8),
    (18, 3, 1, 'Submitted', '2026-12-08 14:10:00', 'Request submitted and paid online.', 18),
    (19, 1, 1, 'Submitted', '2026-12-06 22:45:00', 'Request submitted and paid online.', 19),
    (19, 1, 2, 'Courier Assigned', '2026-12-06 23:36:00', 'Task accepted by the courier.', 8),
    (19, 1, 3, 'Attachments Verified', '2026-12-07 02:08:00', 'All attachments checked against the requirements.', 8),
    (19, 1, 4, 'At Registry Office', '2026-12-07 06:15:00', 'File submitted at the registry office.', 8),
    (19, 1, 5, 'Document Issued', '2026-12-07 10:36:00', 'Document issued and collected from the agency.', 8),
    (20, 1, 1, 'Submitted', '2026-12-08 09:15:00', 'Request submitted and paid online.', 20),
    (21, 1, 1, 'Submitted', '2026-12-07 22:40:00', 'Request submitted and paid online.', 21),
    (22, 1, 1, 'Submitted', '2026-11-22 16:40:00', 'Request submitted and paid online.', 22),
    (22, 1, 2, 'Courier Assigned', '2026-11-22 18:27:00', 'Task accepted by the courier.', 5),
    (22, 1, 3, 'Attachments Verified', '2026-11-22 23:15:00', 'All attachments checked against the requirements.', 5),
    (22, 1, 4, 'At Registry Office', '2026-11-23 03:22:00', 'File submitted at the registry office.', 5),
    (22, 1, 5, 'Document Issued', '2026-11-23 04:39:00', 'Document issued and collected from the agency.', 5),
    (22, 1, 6, 'Out for Delivery', '2026-11-23 09:15:00', 'On the way to the client.', 5),
    (22, 1, 7, 'Delivered', '2026-11-23 11:06:00', 'Delivered and signed by the client.', 5),
    (22, 2, 1, 'Submitted', '2026-12-06 19:00:00', 'Request submitted and paid online.', 22),
    (22, 2, 2, 'Courier Assigned', '2026-12-06 19:44:00', 'Dispatched by admin. ', 43),
    (22, 2, 3, 'Attachments Verified', '2026-12-06 23:46:00', 'All attachments checked against the requirements.', 4),
    (22, 2, 4, 'At Registry Office', '2026-12-07 01:26:00', 'File submitted at the registry office.', 4),
    (23, 1, 1, 'Submitted', '2026-11-19 18:15:00', 'Request submitted and paid online.', 23),
    (23, 1, 2, 'Courier Assigned', '2026-11-19 20:04:00', 'Task accepted by the courier.', 8),
    (23, 1, 3, 'Attachments Verified', '2026-11-20 00:50:00', 'All attachments checked against the requirements.', 8),
    (23, 1, 4, 'At Registry Office', '2026-11-20 04:46:00', 'File submitted at the registry office.', 8),
    (23, 1, 5, 'Document Issued', '2026-11-20 07:54:00', 'Document issued and collected from the agency.', 8),
    (23, 1, 6, 'Out for Delivery', '2026-11-20 11:36:00', 'On the way to the client.', 8),
    (23, 1, 7, 'Delivered', '2026-11-20 13:37:00', 'Delivered and signed by the client.', 8),
    (23, 2, 1, 'Submitted', '2026-12-07 11:00:00', 'Request submitted and paid online.', 23),
    (23, 2, 2, 'Courier Assigned', '2026-12-07 13:12:00', 'Dispatched by admin. ', 42),
    (24, 1, 1, 'Submitted', '2026-12-04 10:50:00', 'Request submitted and paid online.', 24),
    (24, 1, 2, 'Courier Assigned', '2026-12-04 13:05:00', 'Dispatched by admin. ', 42),
    (24, 1, 3, 'Attachments Verified', '2026-12-04 15:49:00', 'All attachments checked against the requirements.', 7),
    (24, 1, 4, 'At Registry Office', '2026-12-04 16:57:00', 'File submitted at the registry office.', 7),
    (24, 1, 5, 'Document Issued', '2026-12-04 18:42:00', 'Document issued and collected from the agency.', 7),
    (24, 1, 6, 'Out for Delivery', '2026-12-04 21:35:00', 'On the way to the client.', 7),
    (24, 1, 7, 'Delivered', '2026-12-05 02:08:00', 'Delivered and signed by the client.', 7),
    (25, 1, 1, 'Submitted', '2026-11-06 13:30:00', 'Request submitted and paid online.', 25),
    (25, 1, 2, 'Courier Assigned', '2026-11-06 14:52:00', 'Dispatched by admin. ', 43),
    (25, 1, 3, 'Attachments Verified', '2026-11-06 18:32:00', 'All attachments checked against the requirements.', 4),
    (25, 1, 4, 'At Registry Office', '2026-11-06 21:18:00', 'File submitted at the registry office.', 4),
    (25, 1, 5, 'Document Issued', '2026-11-06 22:27:00', 'Document issued and collected from the agency.', 4),
    (25, 1, 6, 'Out for Delivery', '2026-11-07 02:23:00', 'On the way to the client.', 4),
    (25, 1, 7, 'Delivered', '2026-11-07 03:33:00', 'Delivered and signed by the client.', 4),
    (26, 1, 1, 'Submitted', '2026-10-31 14:15:00', 'Request submitted and paid online.', 26),
    (26, 1, 2, 'Courier Assigned', '2026-10-31 15:48:00', 'Task accepted by the courier.', 4),
    (26, 1, 3, 'Attachments Verified', '2026-10-31 19:38:00', 'All attachments checked against the requirements.', 4),
    (26, 1, 4, 'Cancelled', '2026-10-31 21:19:00', 'Cancelled by the client. Reason: Will get it from the agency myself', 26),
    (26, 2, 1, 'Submitted', '2026-11-14 15:10:00', 'Request submitted and paid online.', 26),
    (26, 2, 2, 'Courier Assigned', '2026-11-14 17:15:00', 'Dispatched by admin. ', 43),
    (26, 2, 3, 'Attachments Verified', '2026-11-14 20:04:00', 'All attachments checked against the requirements.', 8),
    (26, 2, 4, 'At Registry Office', '2026-11-14 23:02:00', 'File submitted at the registry office.', 8),
    (26, 2, 5, 'Document Issued', '2026-11-15 01:26:00', 'Document issued and collected from the agency.', 8),
    (26, 2, 6, 'Out for Delivery', '2026-11-15 04:15:00', 'On the way to the client.', 8),
    (26, 2, 7, 'Delivered', '2026-11-15 06:00:00', 'Delivered and signed by the client.', 8),
    (27, 1, 1, 'Submitted', '2026-11-10 15:00:00', 'Request submitted and paid online.', 27),
    (27, 1, 2, 'Courier Assigned', '2026-11-10 16:52:00', 'Task accepted by the courier.', 4),
    (27, 1, 3, 'Attachments Verified', '2026-11-10 19:53:00', 'All attachments checked against the requirements.', 4),
    (27, 1, 4, 'At Registry Office', '2026-11-10 23:59:00', 'File submitted at the registry office.', 4),
    (27, 1, 5, 'Document Issued', '2026-11-11 04:42:00', 'Document issued and collected from the agency.', 4),
    (27, 1, 6, 'Out for Delivery', '2026-11-11 09:16:00', 'On the way to the client.', 4),
    (27, 1, 7, 'Delivered', '2026-11-11 10:16:00', 'Delivered and signed by the client.', 4),
    (27, 2, 1, 'Submitted', '2026-12-04 13:20:00', 'Request submitted and paid online.', 27),
    (27, 2, 2, 'Courier Assigned', '2026-12-04 14:52:00', 'Dispatched by admin. ', 42),
    (27, 2, 3, 'Attachments Verified', '2026-12-04 15:55:00', 'All attachments checked against the requirements.', 6),
    (27, 2, 4, 'At Registry Office', '2026-12-04 19:16:00', 'File submitted at the registry office.', 6),
    (27, 2, 5, 'Document Issued', '2026-12-04 21:36:00', 'Document issued and collected from the agency.', 6),
    (27, 2, 6, 'Out for Delivery', '2026-12-05 01:38:00', 'On the way to the client.', 6),
    (27, 2, 7, 'Delivered', '2026-12-05 03:24:00', 'Delivered and signed by the client.', 6),
    (28, 1, 1, 'Submitted', '2026-11-08 15:30:00', 'Request submitted and paid online.', 28),
    (28, 1, 2, 'Courier Assigned', '2026-11-08 17:17:00', 'Task accepted by the courier.', 4),
    (28, 1, 3, 'Attachments Verified', '2026-11-08 20:58:00', 'All attachments checked against the requirements.', 4),
    (28, 1, 4, 'At Registry Office', '2026-11-08 23:30:00', 'File submitted at the registry office.', 4),
    (28, 1, 5, 'Document Issued', '2026-11-09 00:42:00', 'Document issued and collected from the agency.', 4),
    (28, 1, 6, 'Out for Delivery', '2026-11-09 01:42:00', 'On the way to the client.', 4),
    (28, 1, 7, 'Delivered', '2026-11-09 06:31:00', 'Delivered and signed by the client.', 4),
    (28, 2, 1, 'Submitted', '2026-12-06 09:45:00', 'Request submitted and paid online.', 28),
    (28, 2, 2, 'Courier Assigned', '2026-12-06 12:00:00', 'Dispatched by admin. ', 43),
    (28, 2, 3, 'Attachments Verified', '2026-12-06 14:27:00', 'All attachments checked against the requirements.', 5),
    (29, 1, 1, 'Submitted', '2026-12-07 18:45:00', 'Request submitted and paid online.', 29),
    (29, 1, 2, 'Courier Assigned', '2026-12-07 21:03:00', 'Dispatched by admin. ', 43),
    (29, 1, 3, 'Attachments Verified', '2026-12-08 01:15:00', 'All attachments checked against the requirements.', 8),
    (29, 1, 4, 'At Registry Office', '2026-12-08 06:03:00', 'File submitted at the registry office.', 8),
    (29, 1, 5, 'Document Issued', '2026-12-08 08:58:00', 'Document issued and collected from the agency.', 8),
    (29, 1, 6, 'Out for Delivery', '2026-12-08 10:20:00', 'On the way to the client.', 8),
    (30, 1, 1, 'Submitted', '2026-12-07 14:50:00', 'Request submitted and paid online.', 30),
    (30, 1, 2, 'Courier Assigned', '2026-12-07 16:59:00', 'Dispatched by admin. ', 42),
    (31, 1, 1, 'Submitted', '2026-11-16 18:00:00', 'Request submitted and paid online.', 31),
    (31, 1, 2, 'Courier Assigned', '2026-11-16 20:16:00', 'Dispatched by admin. ', 43),
    (31, 1, 3, 'Attachments Verified', '2026-11-17 00:52:00', 'All attachments checked against the requirements.', 5),
    (31, 1, 4, 'At Registry Office', '2026-11-17 04:37:00', 'File submitted at the registry office.', 5),
    (31, 1, 5, 'Document Issued', '2026-11-17 09:27:00', 'Document issued and collected from the agency.', 5),
    (31, 1, 6, 'Out for Delivery', '2026-11-17 12:07:00', 'On the way to the client.', 5),
    (31, 1, 7, 'Delivered', '2026-11-17 13:19:00', 'Delivered and signed by the client.', 5);
GO

-- 16. LEGAL_DELEGATION 
INSERT INTO Wasaeq.LEGAL_DELEGATION
    (delegation_id, authorization_text, signed_at, courier_user_id, client_user_id, request_no)
VALUES
    (1, 'I authorize the assigned courier to collect my document.', '2026-10-30 19:28:00', 7, 13, 1),
    (2, 'I authorize the assigned courier to collect my document.', '20261124 11:45:00', 5, 12, 2),
    (3, 'I authorize the assigned courier to collect my document.', '20261122 14:25:00', 4, 15, 1),
    (4, 'I authorize the assigned courier to collect my document.', '20261122 18:35:00', 5, 22, 1),
    (5, 'I authorize the assigned courier to collect my document.', '20261119 20:15:00', 8, 23, 1),
    (6, 'I authorize the assigned courier to collect my document.', '20261204 13:15:00', 7, 24, 1),
    (7, 'I authorize the assigned courier to collect my document.', '20261106 15:00:00', 4, 25, 1),
    (8, 'I authorize the assigned courier to collect my document.', '20261114 17:25:00', 8, 26, 2),
    (9, 'I authorize the assigned courier to collect my document.', '20261110 17:00:00', 4, 27, 1),
    (10, 'I authorize the assigned courier to collect my document.', '20261204 15:00:00', 6, 27, 2),
    (11, 'I authorize the assigned courier to collect my document.', '20261108 17:25:00', 4, 28, 1),
    (12, 'I authorize the assigned courier to collect my document.', '20261116 20:25:00', 5, 31, 1),
    (13, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 61, 12, 10),
    (14, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 62, 13, 10),
    (15, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 63, 14, 10),
    (16, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 64, 15, 10),
    (17, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 65, 16, 10),
    (18, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 66, 17, 10),
    (19, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 67, 18, 10),
    (20, 'I authorize the assigned courier to collect my birth certificate.', '20261201 10:15:00', 68, 19, 10);
    GO


--7. Additional PAYMENT_TRANSACTION tuples
INSERT INTO Wasaeq.PAYMENT_TRANSACTION
(transaction_id, amount, payment_method, payment_status,
 gateway_ref, paid_at, client_user_id, request_no)
VALUES
(7, 300.00, 'Credit Card', 'Success', 'GW-100007', '20261124 10:45:00', 12, 2),
(8, 200.00, 'Fawry', 'Success', 'GW-100008', '20261204 10:55:00', 24, 1),
(9, 100.00, 'Vodafone Cash', 'Success', 'GW-100009', '20261106 13:35:00', 25, 1),
(10, 250.00, 'InstaPay', 'Success', 'GW-100010', '20261114 15:15:00', 26, 2),
(11, 100.00, 'Credit Card', 'Success', 'GW-100011', '20261110 15:05:00', 27, 1),
(12, 300.00, 'Fawry', 'Success', 'GW-100012', '20261108 15:35:00', 28, 1),
(13, 200.00, 'InstaPay', 'Success', 'GW-100013', '20261116 18:05:00', 31, 1),
(14, 100.00, 'Credit Card', 'Success', 'GW-100014', '20261201 09:05:00', 12, 10),
(15, 100.00, 'Fawry', 'Success', 'GW-100015', '20261201 09:05:00', 13, 10),
(16, 100.00, 'Vodafone Cash', 'Success', 'GW-100016', '20261201 09:05:00', 14, 10),
(17, 100.00, 'Credit Card', 'Success', 'GW-100017', '20261201 09:05:00', 15, 10),
(18, 100.00, 'InstaPay', 'Success', 'GW-100018', '20261201 09:05:00', 16, 10),
(19, 100.00, 'Fawry', 'Success', 'GW-100019', '20261201 09:05:00', 17, 10),
(20, 100.00, 'Credit Card', 'Success', 'GW-100020', '20261201 09:05:00', 18, 10),
(21, 100.00, 'Vodafone Cash', 'Success', 'GW-100021', '20261201 09:05:00', 19, 10);
GO

-- 17. PAYMENT_TRANSACTION 
INSERT INTO Wasaeq.PAYMENT_TRANSACTION
    (transaction_id, amount, payment_method, payment_status, gateway_ref, paid_at, client_user_id, request_no)
VALUES
    (1, 100.00, 'Credit Card', 'Success', 'GW-100001', '2026-11-22 13:15:00', 15, 1),
    (2, 150.00, 'Vodafone Cash', 'Success', 'GW-100002', '2026-11-22 16:45:00', 22, 1),
    (3, 350.00, 'Credit Card', 'Failed', 'GW-100003', '2026-10-30 17:11:00', 13, 1),
    (4, 350.00, 'Fawry', 'Success', 'GW-100004', '2026-10-30 17:15:00', 13, 1),
    (5, 200.00, 'Credit Card', 'Success', 'GW-100005', '2026-11-19 18:20:00', 23, 1),
    (6, 350.00, 'InstaPay', 'Success', 'GW-100006', '2026-12-04 13:25:00', 27, 2);
GO

-- 18. FEEDBACK_REVIEW 
INSERT INTO Wasaeq.FEEDBACK_REVIEW
    (review_id, rating_stars, comment, review_date, client_user_id, request_no)
VALUES
    (1, 5, 'Fast and smooth service', '2026-11-23 19:24:00', 15, 1),
    (2, 4, 'Good, courier was polite', '2026-11-23 23:06:00', 22, 1),
    (3, 3, 'Delivery was a bit late', '2026-10-31 23:12:00', 13, 1),
    (4, 5, 'Excellent, will use again', '2026-11-21 01:37:00', 23, 1),
    (5, 4, 'Good service and communication.', '20261125 12:00:00', 12, 2),
    (6, 5, 'Professional courier.', '20261205 12:00:00', 24, 1),
    (7, 4, 'Good overall experience.', '20261107 12:00:00', 25, 1),
    (8, 5, 'Document received successfully.', '20261115 12:00:00', 26, 2),
    (9, 4, 'Helpful customer service.', '20261111 12:00:00', 27, 1),
    (10, 5, 'Excellent delivery service.', '20261205 12:00:00', 27, 2),
    (11, 3, 'Processing could be faster.', '20261109 12:00:00', 28, 1),
    (12, 4, 'Satisfied with the service.', '20261117 18:00:00', 31, 1),
    (13, 5, 'Fast delivery and easy process.', '20261202', 12, 10),
    (14, 4, 'Good service.', '20261202', 13, 10),
    (15, 5, 'Very professional courier.', '20261202', 14, 10),
    (16, 4, 'Document arrived on time.', '20261202', 15, 10),
    (17, 5, 'Excellent experience.', '20261202', 16, 10),
    (18, 3, 'Communication could be improved.', '20261202', 17, 10),
    (19, 4, 'Reliable document delivery.', '20261202', 18, 10),
    (20, 5, 'Very satisfied with the application.', '20261202', 19, 10);
GO

-- 19. SUPPORT_TICKET 
INSERT INTO Wasaeq.SUPPORT_TICKET
    (ticket_id, ticket_type, subject, description, status, created_at, resolved_at, resolution_note, client_user_id, request_client_user_id, request_no, resolved_by_admin_id)
VALUES
    (1, 'Complaint', 'Late delivery', 'My document arrived two days late.', 'Resolved', '2026-11-01 11:12:00', '2026-11-02 11:12:00', 'Apologized and offered a discount.', 13, 13, 1, 44),
    (2, 'Refund Request', 'Payment failed then charged', 'First payment failed but I was charged.', 'Resolved', '2026-11-01 11:12:00', '2026-11-02 11:12:00', 'Duplicate charge refunded.', 13, 13, 1, 44),
    (3, 'Complaint', 'Wrong address', 'Courier went to the wrong address.', 'In Progress', '2026-12-06 03:24:00', NULL, NULL, 27, 27, 2, NULL),
    (4, 'Feedback', 'App suggestion', 'Please add dark mode.', 'Open', '2026-11-24 11:06:00', NULL, NULL, 22, NULL, NULL, NULL),
    (5, 'Inquiry', 'Document requirements', 'Which documents do I need for a family record?', 'Open', '2026-11-21 13:37:00', NULL, NULL, 23, NULL, NULL, NULL),
    (6, 'Complaint', 'Delivery delay','The delivery took longer than expected.','Resolved', '20261125', '20261126','Delivery circumstances explained.',12, 12, 2, 44),
    (7, 'Inquiry', 'Required documents','What documents are required for a birth certificate?', 'Resolved', '20261201', '20261202', 'Required documents explained.',14, NULL, NULL, 55),
    (8, 'Complaint', 'Tracking issue','The tracking information was not updated.','Resolved', '20261123', '20261124','Tracking information reviewed.',15, 15, 1, 56),
    (9, 'Inquiry', 'Express delivery','Can I select express delivery?','Open', '20261205', NULL, NULL,16, NULL, NULL, NULL),
    (10, 'Feedback', 'Application design','The application is easy to use.','Resolved', '20261202', '20261203','Feedback recorded.',17, NULL, NULL, 55),
    (11, 'Complaint', 'Courier communication','I could not contact the courier.','In Progress', '20261207', NULL, NULL,18, 18, 1, NULL),
    (12, 'Inquiry', 'Delivery coverage','Is delivery available in Alexandria?','Open', '20261205', NULL, NULL,19, NULL, NULL, NULL),
    (13, 'Complaint', 'Request processing','I need an update on my submitted request.','Open', '20261208 12:00:00', NULL, NULL,20, 20, 1, NULL),
    (14, 'Inquiry', 'Document requirements','Can I replace an uploaded attachment?','Open', '20261208', NULL, NULL,21, 21, 1, NULL),
    (15, 'Refund Request', 'Delivery fee','I would like the delivery fee to be reviewed.','In Progress', '20261125', NULL, NULL,12, 12, 2, NULL),
    (16, 'Feedback', 'Payment options','Please provide additional payment methods.','Open', '20261202', NULL, NULL,23, NULL, NULL, NULL),
    (17, 'Complaint', 'Receipt download','I could not download my receipt.','Resolved', '20261205', '20261206','Receipt information provided.',24, 24, 1, 56),
    (18, 'Inquiry', 'Account settings','How can I change my default address?','Resolved', '20261202', '20261203','Profile settings explained.',25, NULL, NULL, 44),
    (19, 'Refund Request', 'Payment review','Please review the amount charged for my request.','Open', '20261205', NULL, NULL,27, 27, 2, NULL),
    (20, 'Complaint', 'Delivery instructions','The courier did not follow the delivery instructions.','Open', '20261118', NULL, NULL,31, 31, 1, NULL);
    
GO

INSERT INTO Wasaeq.STATUS_LOG
    (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id)
SELECT r.client_user_id, r.request_no, s.log_no, s.status_value,
       DATEADD(MINUTE, s.minutes_after, r.created_at), s.notes,
       CASE s.who WHEN 'client' THEN r.client_user_id
                  WHEN 'admin'  THEN r.dispatched_by_admin_id
                  ELSE r.courier_user_id END
FROM Wasaeq.SERVICE_REQUEST r
CROSS JOIN (VALUES
    (1, 'Submitted',            0,   'Request submitted and paid online.',                 'client'),
    (2, 'Courier Assigned',     60,  'Dispatched by admin.',                               'admin'),
    (3, 'Attachments Verified', 120, 'All attachments checked against the requirements.',  'courier'),
    (4, 'At Registry Office',   210, 'File submitted at the registry office.',             'courier'),
    (5, 'Document Issued',      360, 'Document issued and collected from the agency.',     'courier'),
    (6, 'Out for Delivery',     480, 'On the way to the client.',                          'courier'),
    (7, 'Delivered',            600, 'Delivered to the client.',                           'courier')
) AS s(log_no, status_value, minutes_after, notes, who)
WHERE r.current_status = 'Delivered'
  AND NOT EXISTS (SELECT 1 FROM Wasaeq.STATUS_LOG l
                  WHERE l.client_user_id = r.client_user_id AND l.request_no = r.request_no);
GO

INSERT INTO Wasaeq.PAYMENT_TRANSACTION
    (transaction_id, amount, payment_method, payment_status, gateway_ref, paid_at, client_user_id, request_no)
SELECT m.max_id + x.rn, x.total_amount, 'Credit Card',
       CASE WHEN x.current_status = 'Cancelled' THEN 'Refunded' ELSE 'Success' END,
       'GW-' + CAST(100000 + m.max_id + x.rn AS VARCHAR(10)),
       DATEADD(MINUTE, 5, x.created_at), x.client_user_id, x.request_no
FROM (SELECT r.*, ROW_NUMBER() OVER (ORDER BY r.created_at, r.client_user_id, r.request_no) AS rn
      FROM Wasaeq.SERVICE_REQUEST r
      WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION p
                        WHERE p.client_user_id = r.client_user_id AND p.request_no = r.request_no
                          AND p.payment_status IN ('Success', 'Refunded'))) AS x
CROSS JOIN (SELECT MAX(transaction_id) AS max_id FROM Wasaeq.PAYMENT_TRANSACTION) AS m;
GO

UPDATE c
SET rating = x.avg_stars
FROM Wasaeq.COURIER c
OUTER APPLY (SELECT CAST(AVG(CAST(f.rating_stars AS DECIMAL(5,2))) AS DECIMAL(3,2)) AS avg_stars
             FROM Wasaeq.FEEDBACK_REVIEW f
             JOIN Wasaeq.SERVICE_REQUEST r
               ON r.client_user_id = f.client_user_id AND r.request_no = f.request_no
             WHERE r.courier_user_id = c.user_id) AS x;
GO

UPDATE Wasaeq.CLIENT
SET national_id = RIGHT('00000000000000' + CAST(user_id AS VARCHAR(10)), 14)
WHERE LEN(national_id) <> 14 OR national_id LIKE '%[^0-9]%';
GO

UPDATE u
SET approved_by_admin_id = (SELECT MIN(a.user_id) FROM Wasaeq.ADMIN a),
    approved_at = u.created_at
FROM Wasaeq.[USER] u
WHERE u.account_status = 'Active'
  AND u.approved_by_admin_id IS NULL
  AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN a WHERE a.user_id = u.user_id);
GO

UPDATE Wasaeq.[USER]
SET password_hash = '100000.4CVJVtk4j8jPh1FEvspw2Q==.40RDy1QcB12N7cUd3d0WgXl2zCeECaO3dBobAHxmskw='
WHERE password_hash LIKE 'HASH_PLACEHOLDER%';
GO

ALTER TABLE Wasaeq.[USER] ADD CONSTRAINT UQ_USER_username UNIQUE (username);
ALTER TABLE Wasaeq.[USER] ADD CONSTRAINT CK_USER_status
    CHECK (account_status IN ('Pending', 'Active', 'Suspended', 'Rejected'));
ALTER TABLE Wasaeq.[USER] ADD CONSTRAINT DF_USER_status  DEFAULT 'Pending'  FOR account_status;
ALTER TABLE Wasaeq.[USER] ADD CONSTRAINT DF_USER_created DEFAULT GETDATE() FOR created_at;

ALTER TABLE Wasaeq.COURIER ADD CONSTRAINT CK_COURIER_duty   CHECK (duty_status IN ('Online', 'Offline'));
ALTER TABLE Wasaeq.COURIER ADD CONSTRAINT CK_COURIER_rating CHECK (rating BETWEEN 0 AND 5);
ALTER TABLE Wasaeq.COURIER ADD CONSTRAINT DF_COURIER_duty   DEFAULT 'Offline' FOR duty_status;

ALTER TABLE Wasaeq.DOCUMENT_TYPE        ADD CONSTRAINT CK_DOCTYPE_fee   CHECK (base_fee > 0);
ALTER TABLE Wasaeq.DELIVERY_SPEED_TIER  ADD CONSTRAINT CK_TIER_hours    CHECK (max_hours > 0);
ALTER TABLE Wasaeq.DELIVERY_SPEED_TIER  ADD CONSTRAINT CK_TIER_fee      CHECK (extra_fee >= 0);
ALTER TABLE Wasaeq.DOCUMENT_REQUIREMENT ADD CONSTRAINT DF_REQ_mandatory DEFAULT 1 FOR is_mandatory;

ALTER TABLE Wasaeq.SERVICE_REQUEST ADD CONSTRAINT CK_REQUEST_status CHECK (current_status IN
    ('Submitted', 'Courier Assigned', 'Attachments Verified', 'At Registry Office',
     'Document Issued', 'Out for Delivery', 'Delivered', 'Cancelled'));
ALTER TABLE Wasaeq.SERVICE_REQUEST ADD CONSTRAINT CK_REQUEST_total   CHECK (total_amount > 0);
ALTER TABLE Wasaeq.SERVICE_REQUEST ADD CONSTRAINT DF_REQUEST_status  DEFAULT 'Submitted' FOR current_status;
ALTER TABLE Wasaeq.SERVICE_REQUEST ADD CONSTRAINT DF_REQUEST_created DEFAULT GETDATE()   FOR created_at;

ALTER TABLE Wasaeq.ATTACHMENT ADD CONSTRAINT CK_ATTACH_status CHECK (verification_status IN ('Pending', 'Verified', 'Rejected'));
ALTER TABLE Wasaeq.ATTACHMENT ADD CONSTRAINT CK_ATTACH_type   CHECK (file_type IN ('PDF', 'JPG', 'JPEG', 'PNG'));
ALTER TABLE Wasaeq.ATTACHMENT ADD CONSTRAINT DF_ATTACH_status   DEFAULT 'Pending' FOR verification_status;
ALTER TABLE Wasaeq.ATTACHMENT ADD CONSTRAINT DF_ATTACH_uploaded DEFAULT GETDATE() FOR uploaded_at;

ALTER TABLE Wasaeq.STATUS_LOG ADD CONSTRAINT CK_LOG_status CHECK (status_value IN
    ('Submitted', 'Courier Assigned', 'Attachments Verified', 'At Registry Office',
     'Document Issued', 'Out for Delivery', 'Delivered', 'Cancelled'));
ALTER TABLE Wasaeq.STATUS_LOG ADD CONSTRAINT DF_LOG_time DEFAULT GETDATE() FOR logged_at;

ALTER TABLE Wasaeq.PAYMENT_TRANSACTION ADD CONSTRAINT CK_PAY_amount CHECK (amount > 0);
ALTER TABLE Wasaeq.PAYMENT_TRANSACTION ADD CONSTRAINT CK_PAY_status CHECK (payment_status IN ('Success', 'Failed', 'Pending', 'Refunded'));

ALTER TABLE Wasaeq.FEEDBACK_REVIEW ADD CONSTRAINT DF_REVIEW_date DEFAULT GETDATE() FOR review_date;

ALTER TABLE Wasaeq.SUPPORT_TICKET ADD CONSTRAINT CK_TICKET_status CHECK (status IN ('Open', 'In Progress', 'Resolved', 'Closed'));
ALTER TABLE Wasaeq.SUPPORT_TICKET ADD CONSTRAINT CK_TICKET_type   CHECK (ticket_type IN ('Complaint', 'Refund Request', 'Dispute', 'Inquiry', 'Feedback'));
ALTER TABLE Wasaeq.SUPPORT_TICKET ADD CONSTRAINT DF_TICKET_status  DEFAULT 'Open'    FOR status;
ALTER TABLE Wasaeq.SUPPORT_TICKET ADD CONSTRAINT DF_TICKET_created DEFAULT GETDATE() FOR created_at;
GO


-- ---------------------------------------Verify --------------------------------.
SELECT 'USER' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.[USER]
UNION ALL
SELECT 'CLIENT' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.CLIENT
UNION ALL
SELECT 'ADMIN' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.ADMIN
UNION ALL
SELECT 'SERVICE_ZONE' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.SERVICE_ZONE
UNION ALL
SELECT 'SERVICE_ZONE_DISTRICT' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.SERVICE_ZONE_DISTRICT
UNION ALL
SELECT 'COURIER' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.COURIER
UNION ALL
SELECT 'COURIER_ZONE' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.COURIER_ZONE
UNION ALL
SELECT 'DOCUMENT_TYPE' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.DOCUMENT_TYPE
UNION ALL
SELECT 'DOCUMENT_REQUIREMENT' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.DOCUMENT_REQUIREMENT
UNION ALL
SELECT 'DELIVERY_SPEED_TIER' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.DELIVERY_SPEED_TIER
UNION ALL
SELECT 'GOV_AGENCY' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.GOV_AGENCY
UNION ALL
SELECT 'AGENCY_DOCUMENT_TYPE' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.AGENCY_DOCUMENT_TYPE
UNION ALL
SELECT 'SERVICE_REQUEST' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.SERVICE_REQUEST
UNION ALL
SELECT 'ATTACHMENT' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.ATTACHMENT
UNION ALL
SELECT 'STATUS_LOG' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.STATUS_LOG
UNION ALL
SELECT 'LEGAL_DELEGATION' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.LEGAL_DELEGATION
UNION ALL
SELECT 'PAYMENT_TRANSACTION' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.PAYMENT_TRANSACTION
UNION ALL
SELECT 'FEEDBACK_REVIEW' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.FEEDBACK_REVIEW
UNION ALL
SELECT 'SUPPORT_TICKET' AS Table_Name, COUNT(*) AS Total_Records FROM Wasaeq.SUPPORT_TICKET;
GO
