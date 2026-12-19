


USE WasaeqExpress;
GO

-- ==================== GUEST ====================


SELECT doc_type_id, name, base_fee, description FROM Wasaeq.DOCUMENT_TYPE;
SELECT doc_type_id, name, base_fee, description FROM Wasaeq.DOCUMENT_TYPE WHERE name LIKE '%Birth%';
SELECT DISTINCT Z.city, D.district FROM Wasaeq.SERVICE_ZONE Z, Wasaeq.SERVICE_ZONE_DISTRICT D WHERE Z.zone_id = D.zone_id;



SELECT doc_type_id, name, base_fee, description FROM Wasaeq.DOCUMENT_TYPE WHERE doc_type_id = 1;
SELECT * FROM Wasaeq.DOCUMENT_REQUIREMENT WHERE doc_type_id = 1;
SELECT * FROM Wasaeq.DELIVERY_SPEED_TIER;
SELECT A.agency_id, A.agency_name, A.address, A.working_hours FROM Wasaeq.GOV_AGENCY A, Wasaeq.AGENCY_DOCUMENT_TYPE AD,
    Wasaeq.SERVICE_ZONE Z, Wasaeq.SERVICE_ZONE_DISTRICT SD WHERE A.agency_id = AD.agency_id AND A.zone_id = Z.zone_id AND
    Z.zone_id = SD.zone_id AND AD.doc_type_id = 1 AND Z.city = 'Cairo' AND SD.district = 'Nasr City';


SELECT user_id, password_hash, account_status FROM Wasaeq.[USER] WHERE (username = 'client15' OR email =
    'client15@example.invalid') AND account_status = 'Active';
SELECT user_id FROM Wasaeq.CLIENT WHERE user_id = 15;
SELECT user_id FROM Wasaeq.COURIER WHERE user_id = 15;
SELECT user_id FROM Wasaeq.ADMIN WHERE user_id = 15;


INSERT INTO Wasaeq.[USER] (user_id, username, full_name, email, password_hash, phone, account_status, created_at) VALUES
    (101, 'newclient', 'Example Client', 'newclient@example.invalid', 'REPLACE_WITH_REAL_PASSWORD_HASH', '01000000000',
    'Pending', '20261208');
INSERT INTO Wasaeq.CLIENT (user_id, national_id) VALUES (101, 'TESTCLIENT101');

-- ==================== CLIENT ====================


SELECT COUNT(*) AS pending_requests FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 15 AND current_status = 'Submitted';
SELECT COUNT(*) AS processing_requests FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 15 AND current_status NOT IN
    ('Submitted', 'Delivered', 'Cancelled');
SELECT COUNT(*) AS completed_requests FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 15 AND current_status = 'Delivered';
SELECT request_no, delivery_street, delivery_district, delivery_city FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 15
    AND current_status = 'Out for Delivery';


SELECT agency_id, agency_name FROM Wasaeq.GOV_AGENCY;
SELECT D.doc_type_id, D.name, D.base_fee FROM Wasaeq.DOCUMENT_TYPE D, Wasaeq.AGENCY_DOCUMENT_TYPE AD WHERE D.doc_type_id =
    AD.doc_type_id AND AD.agency_id = 1;


SELECT U.full_name, U.email, U.phone, C.national_id, C.default_street, C.default_district, C.default_city FROM Wasaeq.[USER]
    U, Wasaeq.CLIENT C WHERE U.user_id = C.user_id AND C.user_id = 15;


INSERT INTO Wasaeq.ATTACHMENT (client_user_id, request_no, attachment_no, file_path, file_type, uploaded_at,
    verification_status, doc_type_id, requirement_no) VALUES (15, 101, 1, 'uploads/test.pdf', 'PDF', '20261208', 'Pending',
    1, 1);


SELECT D.base_fee, T.extra_fee, D.base_fee + T.extra_fee AS total_amount FROM Wasaeq.DOCUMENT_TYPE D,
    Wasaeq.DELIVERY_SPEED_TIER T WHERE D.doc_type_id = 1 AND T.tier_id = 1;
INSERT INTO Wasaeq.SERVICE_REQUEST (client_user_id, request_no, created_at, current_status, delivery_street,
    delivery_district, delivery_city, total_amount, doc_type_id, tier_id, agency_id) SELECT 15, 101, '20261208', 'Submitted',
    '5 Mohamed Farid St', 'Garden City', 'Cairo', D.base_fee + T.extra_fee, D.doc_type_id, T.tier_id, AD.agency_id FROM
    Wasaeq.DOCUMENT_TYPE D, Wasaeq.DELIVERY_SPEED_TIER T, Wasaeq.AGENCY_DOCUMENT_TYPE AD WHERE D.doc_type_id = AD.doc_type_id
    AND D.doc_type_id = 1 AND T.tier_id = 1 AND AD.agency_id = 3;
INSERT INTO Wasaeq.STATUS_LOG (client_user_id, request_no, log_no, status_value, logged_at, notes) VALUES (15, 101, 1,
    'Submitted', '20261208', 'Request created');


SELECT D.requirement_no, D.description FROM Wasaeq.DOCUMENT_REQUIREMENT D, Wasaeq.SERVICE_REQUEST R WHERE D.doc_type_id =
    R.doc_type_id AND R.client_user_id = 18 AND R.request_no = 3 AND D.is_mandatory = 1 AND NOT EXISTS (SELECT * FROM
    Wasaeq.ATTACHMENT A WHERE A.client_user_id = R.client_user_id AND A.request_no = R.request_no AND A.doc_type_id =
    D.doc_type_id AND A.requirement_no = D.requirement_no);
INSERT INTO Wasaeq.PAYMENT_TRANSACTION (transaction_id, amount, payment_method, payment_status, gateway_ref, paid_at,
    client_user_id, request_no) SELECT 101, total_amount, 'Credit Card', 'Success', 'GW-TEST-101', '20261208 23:00:00',
    client_user_id, request_no FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 18 AND request_no = 3 AND current_status =
    'Submitted' AND NOT EXISTS (SELECT * FROM Wasaeq.PAYMENT_TRANSACTION WHERE client_user_id = 18 AND request_no = 3 AND
    payment_status = 'Success');


SELECT transaction_id, request_no, amount, payment_method, gateway_ref, paid_at FROM Wasaeq.PAYMENT_TRANSACTION WHERE
    client_user_id = 27 AND transaction_id = 6 AND payment_status = 'Success';


SELECT R.request_no, R.current_status, A.agency_name, U.full_name AS courier_name FROM Wasaeq.SERVICE_REQUEST R LEFT JOIN
    Wasaeq.GOV_AGENCY A ON R.agency_id = A.agency_id LEFT JOIN Wasaeq.[USER] U ON R.courier_user_id = U.user_id WHERE
    R.client_user_id = 15 AND R.request_no = 2;
SELECT log_no, status_value, logged_at, notes, logged_by_user_id FROM Wasaeq.STATUS_LOG WHERE client_user_id = 15 AND
    request_no = 2 ORDER BY log_no;


SELECT R.request_no, D.name, A.agency_name, R.current_status, R.created_at, R.total_amount FROM Wasaeq.SERVICE_REQUEST R JOIN
    Wasaeq.DOCUMENT_TYPE D ON R.doc_type_id = D.doc_type_id LEFT JOIN Wasaeq.GOV_AGENCY A ON R.agency_id = A.agency_id WHERE
    R.client_user_id = 15 ORDER BY R.created_at DESC;


SELECT * FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 15 AND request_no = 3;
SELECT R.total_amount AS old_total, D.base_fee + T.extra_fee AS new_total, D.base_fee + T.extra_fee - R.total_amount AS
    price_difference FROM Wasaeq.SERVICE_REQUEST R, Wasaeq.DOCUMENT_TYPE D, Wasaeq.DELIVERY_SPEED_TIER T WHERE R.doc_type_id
    = D.doc_type_id AND R.client_user_id = 15 AND R.request_no = 3 AND T.tier_id = 2;

UPDATE Wasaeq.SERVICE_REQUEST SET delivery_street = '30 El-Merghany St', delivery_district = 'Heliopolis', delivery_city =
    'Cairo', tier_id = 2, total_amount = (SELECT D.base_fee + T.extra_fee FROM Wasaeq.DOCUMENT_TYPE D,
    Wasaeq.DELIVERY_SPEED_TIER T WHERE D.doc_type_id = Wasaeq.SERVICE_REQUEST.doc_type_id AND T.tier_id = 2) WHERE
    client_user_id = 15 AND request_no = 3 AND courier_user_id IS NULL AND current_status = 'Submitted' AND NOT EXISTS
    (SELECT * FROM Wasaeq.PAYMENT_TRANSACTION P WHERE P.client_user_id = Wasaeq.SERVICE_REQUEST.client_user_id AND
    P.request_no = Wasaeq.SERVICE_REQUEST.request_no AND P.payment_status = 'Success');

UPDATE Wasaeq.ATTACHMENT SET file_path = 'uploads/replacement.pdf', file_type = 'PDF', uploaded_at = '20261208',
    verification_status = 'Pending' WHERE client_user_id = 15 AND request_no = 3 AND attachment_no = 1 AND EXISTS (SELECT *
    FROM Wasaeq.SERVICE_REQUEST R WHERE R.client_user_id = 15 AND R.request_no = 3 AND R.courier_user_id IS NULL AND
    R.current_status = 'Submitted') AND NOT EXISTS (SELECT * FROM Wasaeq.PAYMENT_TRANSACTION P WHERE P.client_user_id = 15
    AND P.request_no = 3 AND P.payment_status = 'Success');

DELETE FROM Wasaeq.ATTACHMENT WHERE client_user_id = 15 AND request_no = 3 AND attachment_no = 1 AND EXISTS (SELECT * FROM
    Wasaeq.SERVICE_REQUEST R WHERE R.client_user_id = 15 AND R.request_no = 3 AND R.courier_user_id IS NULL AND
    R.current_status = 'Submitted') AND NOT EXISTS (SELECT * FROM Wasaeq.PAYMENT_TRANSACTION P WHERE P.client_user_id = 15
    AND P.request_no = 3 AND P.payment_status = 'Success');


SELECT SUM(amount) AS paid_amount FROM Wasaeq.PAYMENT_TRANSACTION WHERE client_user_id = 20 AND request_no = 1 AND
    payment_status = 'Success';
UPDATE Wasaeq.SERVICE_REQUEST SET current_status = 'Cancelled' WHERE client_user_id = 20 AND request_no = 1 AND
    courier_user_id IS NULL AND current_status = 'Submitted';
INSERT INTO Wasaeq.STATUS_LOG (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id)
VALUES (20, 1, 2, 'Cancelled', '20261208 23:05:00', 'Cancelled by client', 20);


SELECT L.delegation_id, L.request_no, L.authorization_text, L.signed_at, U.full_name FROM Wasaeq.LEGAL_DELEGATION L,
    Wasaeq.[USER] U WHERE L.courier_user_id = U.user_id AND L.client_user_id = 23;

INSERT INTO Wasaeq.LEGAL_DELEGATION (delegation_id, authorization_text, signed_at, courier_user_id, client_user_id,
    request_no) SELECT 101, 'Authorization for this request', '20261208', courier_user_id, client_user_id, request_no FROM
    Wasaeq.SERVICE_REQUEST R WHERE R.client_user_id = 23 AND R.request_no = 2 AND R.courier_user_id IS NOT NULL AND
    R.current_status NOT IN ('Delivered', 'Cancelled') AND NOT EXISTS (SELECT * FROM Wasaeq.LEGAL_DELEGATION L WHERE
    L.client_user_id = R.client_user_id AND L.request_no = R.request_no);


SELECT SUM(amount) AS total_paid, MAX(paid_at) AS last_payment FROM Wasaeq.PAYMENT_TRANSACTION WHERE client_user_id = 27 AND
    payment_status IN ('Success', 'Refunded');
SELECT SUM(amount) AS total_refunded FROM Wasaeq.PAYMENT_TRANSACTION WHERE client_user_id = 27 AND payment_status =
    'Refunded';
SELECT transaction_id, request_no, amount, payment_method, payment_status, paid_at, gateway_ref FROM
    Wasaeq.PAYMENT_TRANSACTION WHERE client_user_id = 27 ORDER BY paid_at DESC;


SELECT R.request_no, D.name FROM Wasaeq.SERVICE_REQUEST R, Wasaeq.DOCUMENT_TYPE D WHERE R.doc_type_id = D.doc_type_id AND
    R.client_user_id = 18 AND R.current_status = 'Delivered' AND NOT EXISTS (SELECT * FROM Wasaeq.FEEDBACK_REVIEW F WHERE
    F.client_user_id = R.client_user_id AND F.request_no = R.request_no);
SELECT ticket_id, subject, status, created_at FROM Wasaeq.SUPPORT_TICKET WHERE client_user_id = 18 ORDER BY created_at DESC;

INSERT INTO Wasaeq.FEEDBACK_REVIEW (review_id, rating_stars, comment, review_date, client_user_id, request_no) SELECT 101, 5,
    'Good service', '20261208 23:25:00', R.client_user_id, R.request_no FROM Wasaeq.SERVICE_REQUEST R WHERE R.client_user_id = 18 AND
    R.request_no = 1 AND R.current_status = 'Delivered' AND NOT EXISTS (SELECT * FROM Wasaeq.FEEDBACK_REVIEW F WHERE
    F.client_user_id = R.client_user_id AND F.request_no = R.request_no);


INSERT INTO Wasaeq.SUPPORT_TICKET (ticket_id, ticket_type, subject, description, status, created_at, client_user_id,
    request_client_user_id, request_no) VALUES (101, 'Complaint', 'Service issue', 'Example description', 'Open', '20261208',
    18, 18, 1);


SELECT T.ticket_id, T.subject, T.description, T.status, T.created_at, T.resolved_at, T.resolution_note, U.full_name AS
    resolved_by FROM Wasaeq.SUPPORT_TICKET T LEFT JOIN Wasaeq.[USER] U ON T.resolved_by_admin_id = U.user_id WHERE
    T.client_user_id = 13 AND T.ticket_id = 1;
UPDATE Wasaeq.SUPPORT_TICKET SET status = 'Closed' WHERE client_user_id = 13 AND ticket_id = 1 AND status = 'Resolved';


UPDATE Wasaeq.[USER] SET full_name = 'Sample Client 15', phone = '01000000000', email = 'client15@example.invalid' WHERE
    user_id = 15;
UPDATE Wasaeq.CLIENT SET default_street = '5 Mohamed Farid St', default_district = 'Garden City', default_city = 'Cairo'
    WHERE user_id = 15;

UPDATE Wasaeq.[USER] SET password_hash = 'REPLACE_WITH_REAL_PASSWORD_HASH' WHERE user_id = 15 AND account_status = 'Active';


SELECT R.request_no, D.doc_type_id, D.name, R.created_at, R.agency_id, R.tier_id FROM Wasaeq.SERVICE_REQUEST R,
    Wasaeq.DOCUMENT_TYPE D WHERE R.doc_type_id = D.doc_type_id AND R.client_user_id = 15 AND R.current_status = 'Delivered';

-- ==================== COURIER ====================


SELECT COUNT(*) AS todays_assignments FROM Wasaeq.SERVICE_REQUEST WHERE courier_user_id = 4 AND assigned_at >= '20261207' AND
    assigned_at < '20261208';
SELECT COUNT(*) AS monthly_completions FROM Wasaeq.SERVICE_REQUEST R WHERE R.courier_user_id = 4 AND R.current_status =
    'Delivered' AND EXISTS (SELECT * FROM Wasaeq.STATUS_LOG L WHERE L.client_user_id = R.client_user_id AND L.request_no =
    R.request_no AND L.status_value = 'Delivered' AND L.logged_at >= '20261201' AND L.logged_at < '20270101');
SELECT R.client_user_id, R.request_no, D.name, R.current_status FROM Wasaeq.SERVICE_REQUEST R, Wasaeq.DOCUMENT_TYPE D WHERE
    R.doc_type_id = D.doc_type_id AND R.courier_user_id = 4 AND R.current_status NOT IN ('Delivered', 'Cancelled');
SELECT Z.zone_id, Z.zone_name, Z.city FROM Wasaeq.COURIER_ZONE CZ, Wasaeq.SERVICE_ZONE Z WHERE CZ.zone_id = Z.zone_id AND
    CZ.courier_user_id = 4;
SELECT AVG(F.rating_stars * 1.0) AS average_rating FROM Wasaeq.FEEDBACK_REVIEW F, Wasaeq.SERVICE_REQUEST R WHERE
    F.client_user_id = R.client_user_id AND F.request_no = R.request_no AND R.courier_user_id = 4 AND R.current_status =
    'Delivered';

UPDATE Wasaeq.COURIER SET duty_status = 'Online' WHERE user_id = 4;


SELECT DISTINCT R.client_user_id, R.request_no, D.name, R.delivery_district, R.delivery_city, T.tier_name, A.agency_name FROM
    Wasaeq.SERVICE_REQUEST R, Wasaeq.DOCUMENT_TYPE D, Wasaeq.DELIVERY_SPEED_TIER T, Wasaeq.GOV_AGENCY A, Wasaeq.COURIER_ZONE
    CZ, Wasaeq.SERVICE_ZONE Z, Wasaeq.SERVICE_ZONE_DISTRICT SD, Wasaeq.COURIER C, Wasaeq.[USER] U WHERE R.doc_type_id =
    D.doc_type_id AND R.tier_id = T.tier_id AND R.agency_id = A.agency_id AND CZ.zone_id = Z.zone_id AND Z.zone_id =
    SD.zone_id AND Z.city = R.delivery_city AND SD.district = R.delivery_district AND CZ.courier_user_id = C.user_id AND
    C.user_id = U.user_id AND C.user_id = 4 AND C.duty_status = 'Online' AND U.account_status = 'Active' AND
    R.courier_user_id IS NULL AND R.current_status = 'Submitted' AND EXISTS (SELECT * FROM Wasaeq.PAYMENT_TRANSACTION P WHERE
    P.client_user_id = R.client_user_id AND P.request_no = R.request_no AND P.payment_status = 'Success' AND P.amount =
    R.total_amount);


UPDATE Wasaeq.SERVICE_REQUEST SET courier_user_id = 4, assigned_at = '20261208 23:05:00', current_status = 'Courier Assigned'
    WHERE client_user_id = 18 AND request_no = 3 AND courier_user_id IS NULL AND current_status = 'Submitted' AND EXISTS
    (SELECT * FROM Wasaeq.PAYMENT_TRANSACTION P WHERE P.client_user_id = 18 AND P.request_no = 3 AND P.payment_status =
    'Success' AND P.amount = Wasaeq.SERVICE_REQUEST.total_amount);

INSERT INTO Wasaeq.STATUS_LOG (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id)
VALUES (18, 3, 2, 'Courier Assigned', '20261208 23:05:00', 'Courier accepted task', 4);
SELECT R.request_no, D.name, U.full_name, U.phone, R.delivery_street, R.delivery_district, R.delivery_city, A.agency_name,
    A.address, A.working_hours FROM Wasaeq.SERVICE_REQUEST R, Wasaeq.DOCUMENT_TYPE D, Wasaeq.[USER] U, Wasaeq.GOV_AGENCY A
    WHERE R.doc_type_id = D.doc_type_id AND R.client_user_id = U.user_id AND R.agency_id = A.agency_id AND R.courier_user_id
    = 4 AND R.client_user_id = 23 AND R.request_no = 2;
SELECT A.attachment_no, A.file_path, A.verification_status, D.description, D.is_mandatory FROM Wasaeq.ATTACHMENT A,
    Wasaeq.DOCUMENT_REQUIREMENT D, Wasaeq.SERVICE_REQUEST R WHERE A.doc_type_id = D.doc_type_id AND A.requirement_no =
    D.requirement_no AND A.client_user_id = R.client_user_id AND A.request_no = R.request_no AND R.courier_user_id = 4 AND
    R.client_user_id = 23 AND R.request_no = 2;
SELECT L.delegation_id, L.authorization_text, L.signed_at FROM Wasaeq.LEGAL_DELEGATION L, Wasaeq.SERVICE_REQUEST R WHERE
    L.client_user_id = R.client_user_id AND L.request_no = R.request_no AND L.courier_user_id = 4 AND R.courier_user_id = 4
    AND R.client_user_id = 15 AND R.request_no = 1;
UPDATE Wasaeq.ATTACHMENT SET verification_status = 'Verified' WHERE client_user_id = 23 AND request_no = 2 AND attachment_no
    = 1 AND EXISTS (SELECT * FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 23 AND request_no = 2 AND courier_user_id = 4
    AND current_status = 'Courier Assigned');


SELECT * FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id = 23 AND request_no = 2 AND courier_user_id = 4;
SELECT L.log_no, L.status_value, L.logged_at, L.notes FROM Wasaeq.STATUS_LOG L, Wasaeq.SERVICE_REQUEST R WHERE
    L.client_user_id = R.client_user_id AND L.request_no = R.request_no AND R.courier_user_id = 4 AND R.client_user_id = 23
    AND R.request_no = 2 ORDER BY L.log_no;
SELECT D.requirement_no, D.description FROM Wasaeq.DOCUMENT_REQUIREMENT D, Wasaeq.SERVICE_REQUEST R WHERE D.doc_type_id =
    R.doc_type_id AND D.is_mandatory = 1 AND R.client_user_id = 23 AND R.request_no = 2 AND R.courier_user_id = 4 AND NOT
    EXISTS (SELECT * FROM Wasaeq.ATTACHMENT A WHERE A.client_user_id = R.client_user_id AND A.request_no = R.request_no AND
    A.doc_type_id = D.doc_type_id AND A.requirement_no = D.requirement_no AND A.verification_status = 'Verified');
UPDATE Wasaeq.SERVICE_REQUEST SET current_status = 'Attachments Verified' WHERE client_user_id = 23 AND request_no = 2 AND
    courier_user_id = 4 AND current_status = 'Courier Assigned' AND NOT EXISTS (SELECT * FROM Wasaeq.ATTACHMENT A WHERE
    A.client_user_id = 23 AND A.request_no = 2 AND A.verification_status <> 'Verified');
INSERT INTO Wasaeq.STATUS_LOG (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id) VALUES
    (23, 2, 3, 'Attachments Verified', '20261208 23:10:00', 'Attachments verified', 4);

UPDATE Wasaeq.SERVICE_REQUEST SET current_status = 'Delivered'
WHERE client_user_id = 18 AND request_no = 1 AND courier_user_id = 6 AND current_status = 'Out for Delivery';

INSERT INTO Wasaeq.STATUS_LOG (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id)
VALUES (18, 1, 7, 'Delivered', '20261208 23:20:00', 'Delivery confirmed', 6);


INSERT INTO Wasaeq.STATUS_LOG (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id) SELECT
    client_user_id, request_no, 5, current_status, '20261208 23:15:00', 'Problem: missing paperwork', 4 FROM
    Wasaeq.SERVICE_REQUEST WHERE client_user_id = 14 AND request_no = 1 AND courier_user_id = 4 AND current_status NOT IN
    ('Delivered', 'Cancelled');


SELECT R.client_user_id, R.request_no, A.agency_name, A.address AS pickup_address, R.delivery_street, R.delivery_district,
    R.delivery_city, R.assigned_at FROM Wasaeq.SERVICE_REQUEST R LEFT JOIN Wasaeq.GOV_AGENCY A ON R.agency_id = A.agency_id
    WHERE R.courier_user_id = 4 AND R.current_status NOT IN ('Delivered', 'Cancelled') AND R.assigned_at >= '20261207' AND
    R.assigned_at < '20261208' ORDER BY R.assigned_at;


SELECT U.full_name, U.email, U.phone, C.vehicle_type, C.duty_status, C.rating FROM Wasaeq.[USER] U, Wasaeq.COURIER C WHERE
    U.user_id = C.user_id AND C.user_id = 4;
SELECT F.rating_stars, F.comment, F.review_date FROM Wasaeq.FEEDBACK_REVIEW F, Wasaeq.SERVICE_REQUEST R WHERE
    F.client_user_id = R.client_user_id AND F.request_no = R.request_no AND R.courier_user_id = 4 AND R.current_status =
    'Delivered' ORDER BY F.review_date DESC;
UPDATE Wasaeq.[USER] SET phone = '01000000000' WHERE user_id = 4;
UPDATE Wasaeq.COURIER SET vehicle_type = 'Motorcycle' WHERE user_id = 4;

UPDATE Wasaeq.COURIER SET rating = (SELECT AVG(F.rating_stars * 1.0) FROM Wasaeq.FEEDBACK_REVIEW F, Wasaeq.SERVICE_REQUEST R
    WHERE F.client_user_id = R.client_user_id AND F.request_no = R.request_no AND R.courier_user_id = 4 AND R.current_status
    = 'Delivered') WHERE user_id = 4;

-- ==================== ADMIN ====================


SELECT COUNT(*) AS active_couriers FROM Wasaeq.COURIER C, Wasaeq.[USER] U WHERE C.user_id = U.user_id AND C.duty_status =
    'Online' AND U.account_status = 'Active';
SELECT COUNT(*) AS total_requests FROM Wasaeq.SERVICE_REQUEST;
SELECT COUNT(*) AS pending_requests FROM Wasaeq.SERVICE_REQUEST WHERE current_status = 'Submitted';
SELECT COUNT(*) AS completed_requests FROM Wasaeq.SERVICE_REQUEST WHERE current_status = 'Delivered';
SELECT SUM(amount) AS todays_income FROM Wasaeq.PAYMENT_TRANSACTION WHERE payment_status = 'Success' AND paid_at >=
    '20261201' AND paid_at < '20261202';
SELECT COUNT(*) AS pending_approvals FROM Wasaeq.[USER] WHERE account_status = 'Pending';
SELECT R.client_user_id, R.request_no, U.full_name, D.name, R.current_status FROM Wasaeq.SERVICE_REQUEST R, Wasaeq.[USER] U,
    Wasaeq.DOCUMENT_TYPE D WHERE R.client_user_id = U.user_id AND R.doc_type_id = D.doc_type_id AND R.courier_user_id IS NULL
    AND R.current_status = 'Submitted' ORDER BY R.created_at;


SELECT R.client_user_id, R.request_no, U.full_name, D.name, R.current_status, R.courier_user_id FROM Wasaeq.SERVICE_REQUEST
    R, Wasaeq.[USER] U, Wasaeq.DOCUMENT_TYPE D WHERE R.client_user_id = U.user_id AND R.doc_type_id = D.doc_type_id ORDER BY
    R.created_at DESC;
SELECT DISTINCT R.client_user_id, R.request_no, U.full_name, D.name, R.current_status FROM Wasaeq.SERVICE_REQUEST R,
    Wasaeq.[USER] U, Wasaeq.DOCUMENT_TYPE D, Wasaeq.SERVICE_ZONE Z, Wasaeq.SERVICE_ZONE_DISTRICT SD WHERE R.client_user_id =
    U.user_id AND R.doc_type_id = D.doc_type_id AND Z.zone_id = SD.zone_id AND Z.city = R.delivery_city AND SD.district =
    R.delivery_district AND Z.zone_id = 2 AND R.current_status = 'Submitted' AND D.name LIKE '%Birth%';
SELECT DISTINCT C.user_id, U.full_name, C.duty_status, C.rating FROM Wasaeq.COURIER C, Wasaeq.[USER] U, Wasaeq.COURIER_ZONE
    CZ, Wasaeq.SERVICE_ZONE Z, Wasaeq.SERVICE_ZONE_DISTRICT SD, Wasaeq.SERVICE_REQUEST R WHERE C.user_id = U.user_id AND
    C.user_id = CZ.courier_user_id AND CZ.zone_id = Z.zone_id AND Z.zone_id = SD.zone_id AND Z.city = R.delivery_city AND
    SD.district = R.delivery_district AND R.client_user_id = 18 AND R.request_no = 3 AND C.duty_status = 'Online' AND
    U.account_status = 'Active';
UPDATE Wasaeq.SERVICE_REQUEST SET courier_user_id = 4, dispatched_by_admin_id = 41, assigned_at = '20261208 23:05:00',
    current_status = 'Courier Assigned' WHERE client_user_id = 18 AND request_no = 3 AND current_status IN ('Submitted',
    'Courier Assigned') AND EXISTS (SELECT * FROM Wasaeq.PAYMENT_TRANSACTION P WHERE P.client_user_id = 18 AND P.request_no =
    3 AND P.payment_status = 'Success' AND P.amount = Wasaeq.SERVICE_REQUEST.total_amount) AND NOT EXISTS (SELECT * FROM
    Wasaeq.LEGAL_DELEGATION WHERE client_user_id = 18 AND request_no = 3 AND courier_user_id <> 4);


SELECT U.user_id, U.full_name, U.email, U.phone, U.account_status, U.approved_at, C.user_id AS client_id, CR.user_id AS
    courier_id, A.user_id AS admin_id FROM Wasaeq.[USER] U LEFT JOIN Wasaeq.CLIENT C ON U.user_id = C.user_id LEFT JOIN
    Wasaeq.COURIER CR ON U.user_id = CR.user_id LEFT JOIN Wasaeq.ADMIN A ON U.user_id = A.user_id;
SELECT U.user_id, U.full_name, U.email, U.account_status, C.national_id, CR.vehicle_type, U.approved_at, A.full_name AS
    approved_by FROM Wasaeq.[USER] U LEFT JOIN Wasaeq.CLIENT C ON U.user_id = C.user_id LEFT JOIN Wasaeq.COURIER CR ON
    U.user_id = CR.user_id LEFT JOIN Wasaeq.[USER] A ON U.approved_by_admin_id = A.user_id WHERE U.user_id = 1;
UPDATE Wasaeq.[USER] SET account_status = 'Active', approved_by_admin_id = 41, approved_at = '20261208' WHERE user_id = 101
    AND account_status IN ('Pending', 'Suspended') AND user_id NOT IN (SELECT user_id FROM Wasaeq.ADMIN);
UPDATE Wasaeq.[USER] SET account_status = 'Rejected' WHERE user_id = 101 AND account_status = 'Pending' AND user_id NOT IN
    (SELECT user_id FROM Wasaeq.ADMIN);
UPDATE Wasaeq.[USER] SET account_status = 'Suspended' WHERE user_id = 1 AND account_status = 'Active' AND user_id NOT IN
    (SELECT user_id FROM Wasaeq.ADMIN);

DELETE FROM Wasaeq.CLIENT WHERE user_id = 101 AND NOT EXISTS (SELECT * FROM Wasaeq.SERVICE_REQUEST WHERE client_user_id =
    101) AND NOT EXISTS (SELECT * FROM Wasaeq.SUPPORT_TICKET WHERE client_user_id = 101);
DELETE FROM Wasaeq.[USER] WHERE user_id = 101 AND NOT EXISTS (SELECT * FROM Wasaeq.CLIENT WHERE user_id = 101) AND NOT EXISTS
    (SELECT * FROM Wasaeq.COURIER WHERE user_id = 101) AND NOT EXISTS (SELECT * FROM Wasaeq.ADMIN WHERE user_id = 101);

DELETE FROM Wasaeq.COURIER_ZONE WHERE courier_user_id = 74 AND NOT EXISTS (SELECT * FROM Wasaeq.SERVICE_REQUEST WHERE
    courier_user_id = 74) AND NOT EXISTS (SELECT * FROM Wasaeq.LEGAL_DELEGATION WHERE courier_user_id = 74) AND NOT EXISTS
    (SELECT * FROM Wasaeq.STATUS_LOG WHERE logged_by_user_id = 74);
DELETE FROM Wasaeq.COURIER WHERE user_id = 74 AND NOT EXISTS (SELECT * FROM Wasaeq.SERVICE_REQUEST WHERE courier_user_id =
    74) AND NOT EXISTS (SELECT * FROM Wasaeq.LEGAL_DELEGATION WHERE courier_user_id = 74) AND NOT EXISTS (SELECT * FROM
    Wasaeq.STATUS_LOG WHERE logged_by_user_id = 74);

DELETE FROM Wasaeq.[USER] WHERE user_id = 74 AND NOT EXISTS (SELECT * FROM Wasaeq.COURIER WHERE user_id = 74) AND NOT EXISTS
    (SELECT * FROM Wasaeq.CLIENT WHERE user_id = 74) AND NOT EXISTS (SELECT * FROM Wasaeq.ADMIN WHERE user_id = 74) AND NOT
    EXISTS (SELECT * FROM Wasaeq.STATUS_LOG WHERE logged_by_user_id = 74);


SELECT D.name, T.tier_name, D.base_fee, T.extra_fee, D.base_fee + T.extra_fee AS total_fee FROM Wasaeq.DOCUMENT_TYPE D,
    Wasaeq.DELIVERY_SPEED_TIER T;
INSERT INTO Wasaeq.DOCUMENT_TYPE (doc_type_id, name, base_fee, description) VALUES (101, 'Example Document', 150.00,
    'Example description');
UPDATE Wasaeq.DOCUMENT_TYPE SET base_fee = 175.00 WHERE doc_type_id = 1;
INSERT INTO Wasaeq.DOCUMENT_REQUIREMENT (doc_type_id, requirement_no, description, is_mandatory) VALUES (101, 1,
    'National ID scan', 1);
UPDATE Wasaeq.DOCUMENT_REQUIREMENT SET description = 'Valid ID scan', is_mandatory = 1 WHERE doc_type_id = 1 AND
    requirement_no = 1;
DELETE FROM Wasaeq.DOCUMENT_REQUIREMENT WHERE doc_type_id = 101 AND requirement_no = 1 AND NOT EXISTS (SELECT * FROM
    Wasaeq.ATTACHMENT WHERE doc_type_id = 101 AND requirement_no = 1);


SELECT A.agency_id, A.agency_name, A.address, A.working_hours, Z.zone_name FROM Wasaeq.GOV_AGENCY A, Wasaeq.SERVICE_ZONE Z
    WHERE A.zone_id = Z.zone_id;
SELECT Z.zone_id, Z.zone_name, Z.city, SD.district FROM Wasaeq.SERVICE_ZONE Z LEFT JOIN Wasaeq.SERVICE_ZONE_DISTRICT SD ON
    Z.zone_id = SD.zone_id;
SELECT A.agency_name, D.name FROM Wasaeq.GOV_AGENCY A, Wasaeq.DOCUMENT_TYPE D, Wasaeq.AGENCY_DOCUMENT_TYPE AD WHERE
    A.agency_id = AD.agency_id AND D.doc_type_id = AD.doc_type_id;
INSERT INTO Wasaeq.SERVICE_ZONE (zone_id, zone_name, city) VALUES (101, 'Example Zone', 'Cairo');
INSERT INTO Wasaeq.SERVICE_ZONE_DISTRICT (zone_id, district) VALUES (101, 'Example District');
UPDATE Wasaeq.SERVICE_ZONE SET zone_name = 'Updated Zone' WHERE zone_id = 101;
DELETE FROM Wasaeq.SERVICE_ZONE_DISTRICT WHERE zone_id = 101 AND district = 'Example District';
INSERT INTO Wasaeq.GOV_AGENCY (agency_id, agency_name, address, working_hours, zone_id) VALUES (101, 'Example Agency',
    'Cairo', '08:00 - 15:00', 1);
UPDATE Wasaeq.GOV_AGENCY SET working_hours = '09:00 - 15:00', zone_id = 1 WHERE agency_id = 101;
INSERT INTO Wasaeq.AGENCY_DOCUMENT_TYPE (agency_id, doc_type_id) VALUES (101, 1);
DELETE FROM Wasaeq.AGENCY_DOCUMENT_TYPE WHERE agency_id = 101 AND doc_type_id = 1 AND NOT EXISTS (SELECT * FROM
    Wasaeq.SERVICE_REQUEST WHERE agency_id = 101 AND doc_type_id = 1);
INSERT INTO Wasaeq.DELIVERY_SPEED_TIER (tier_id, tier_name, max_hours, extra_fee) VALUES (101, 'Example Tier', 24, 50.00);
UPDATE Wasaeq.DELIVERY_SPEED_TIER SET max_hours = 12, extra_fee = 75.00 WHERE tier_id = 101;
INSERT INTO Wasaeq.COURIER_ZONE (courier_user_id, zone_id) VALUES (4, 101);
DELETE FROM Wasaeq.COURIER_ZONE WHERE courier_user_id = 4 AND zone_id = 101 AND (SELECT COUNT(*) FROM Wasaeq.COURIER_ZONE
    WHERE courier_user_id = 4) > 1;


SELECT T.ticket_id, T.ticket_type, T.subject, T.status, T.created_at, U.full_name FROM Wasaeq.SUPPORT_TICKET T, Wasaeq.[USER]
    U WHERE T.client_user_id = U.user_id;
SELECT T.*, R.current_status, R.total_amount FROM Wasaeq.SUPPORT_TICKET T LEFT JOIN Wasaeq.SERVICE_REQUEST R ON
    T.request_client_user_id = R.client_user_id AND T.request_no = R.request_no WHERE T.ticket_id = 19;


UPDATE Wasaeq.SUPPORT_TICKET SET status = 'Resolved', resolution_note = 'Payment reviewed and decision communicated' ,
    resolved_at = '20261208', resolved_by_admin_id = 41 WHERE ticket_id = 19 AND status IN ('Open', 'In Progress');

UPDATE Wasaeq.PAYMENT_TRANSACTION SET payment_status = 'Refunded' WHERE transaction_id = 6 AND payment_status = 'Success' AND
    EXISTS (SELECT * FROM Wasaeq.SUPPORT_TICKET T WHERE T.ticket_id = 19 AND T.ticket_type = 'Refund Request' AND T.status IN
    ('Open', 'In Progress') AND T.request_client_user_id = Wasaeq.PAYMENT_TRANSACTION.client_user_id AND T.request_no =
    Wasaeq.PAYMENT_TRANSACTION.request_no);


SELECT SUM(amount) AS total_revenue FROM Wasaeq.PAYMENT_TRANSACTION WHERE payment_status = 'Success' AND paid_at >=
    '20261201' AND paid_at < '20270101';
SELECT COUNT(*) AS completed_requests FROM Wasaeq.SERVICE_REQUEST R WHERE R.current_status = 'Delivered' AND EXISTS (SELECT *
    FROM Wasaeq.STATUS_LOG L WHERE L.client_user_id = R.client_user_id AND L.request_no = R.request_no AND L.status_value =
    'Delivered' AND L.logged_at >= '20261201' AND L.logged_at < '20270101');
SELECT COUNT(*) AS refund_requests FROM Wasaeq.SUPPORT_TICKET WHERE ticket_type = 'Refund Request' AND created_at >=
    '20261201' AND created_at < '20270101';
SELECT D.name, COUNT(*) AS total_requests FROM Wasaeq.DOCUMENT_TYPE D, Wasaeq.SERVICE_REQUEST R WHERE D.doc_type_id =
    R.doc_type_id AND R.created_at >= '20261201' AND R.created_at < '20270101' GROUP BY D.doc_type_id, D.name ORDER BY
    total_requests DESC;
SELECT R.client_user_id, R.request_no, R.created_at, R.current_status, R.total_amount FROM Wasaeq.SERVICE_REQUEST R,
    Wasaeq.SERVICE_ZONE Z, Wasaeq.SERVICE_ZONE_DISTRICT SD WHERE Z.zone_id = SD.zone_id AND Z.city = R.delivery_city AND
    SD.district = R.delivery_district AND Z.zone_id = 1 AND R.created_at >= '20261201' AND R.created_at < '20270101';
SELECT SUM(P.amount) AS zone_revenue FROM Wasaeq.PAYMENT_TRANSACTION P, Wasaeq.SERVICE_REQUEST R, Wasaeq.SERVICE_ZONE Z,
    Wasaeq.SERVICE_ZONE_DISTRICT SD WHERE P.client_user_id = R.client_user_id AND P.request_no = R.request_no AND Z.zone_id =
    SD.zone_id AND Z.city = R.delivery_city AND SD.district = R.delivery_district AND Z.zone_id = 1 AND P.payment_status =
    'Success' AND P.paid_at >= '20261201' AND P.paid_at < '20270101';


SELECT AVG(DATEDIFF(MINUTE, R.created_at, L.delivered_at) / 60.0) AS average_processing_hours FROM Wasaeq.SERVICE_REQUEST R
    JOIN (SELECT client_user_id, request_no, MIN(logged_at) AS delivered_at FROM Wasaeq.STATUS_LOG WHERE status_value =
    'Delivered' GROUP BY client_user_id, request_no) L ON R.client_user_id = L.client_user_id AND R.request_no = L.request_no
    WHERE R.current_status = 'Delivered' AND L.delivered_at >= '20261201' AND L.delivered_at < '20270101';

SELECT DATEPART(HOUR, created_at) AS request_hour, COUNT(*) AS total_requests FROM Wasaeq.SERVICE_REQUEST WHERE created_at >=
    '20261201' AND created_at < '20270101' GROUP BY DATEPART(HOUR, created_at) ORDER BY total_requests DESC;



SELECT U.user_id, U.full_name, U.email, U.account_status, A.department, A.privilege_level FROM Wasaeq.[USER] U, Wasaeq.ADMIN
    A WHERE U.user_id = A.user_id;
INSERT INTO Wasaeq.[USER] (user_id, username, full_name, email, password_hash, account_status, created_at,
    approved_by_admin_id, approved_at) VALUES (102, 'newadmin', 'Example Admin', 'newadmin@example.invalid',
    'REPLACE_WITH_REAL_PASSWORD_HASH', 'Active', '20261208', 41, '20261208');
INSERT INTO Wasaeq.ADMIN (user_id, department, privilege_level) VALUES (102, 'Operations', 'Admin');

