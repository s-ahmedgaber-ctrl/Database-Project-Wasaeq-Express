USE WasaeqExpress;
GO

SELECT check_id, kind, rule_checked, problems,
       CASE WHEN problems = 0 THEN 'OK' WHEN kind = 'WARNING' THEN 'note' ELSE 'FAIL' END AS result
FROM (
    SELECT 'V1' AS check_id, 'RULE' AS kind, 'Request status is one of the 8 allowed values' AS rule_checked, (SELECT COUNT(*) FROM (SELECT client_user_id, request_no, current_status FROM Wasaeq.SERVICE_REQUEST WHERE current_status IS NULL OR current_status NOT IN ('Submitted','Courier Assigned','Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered','Cancelled')) AS x) AS problems
    UNION ALL
    SELECT 'V2' AS check_id, 'RULE' AS kind, 'Status log value is one of the 8 allowed values' AS rule_checked, (SELECT COUNT(*) FROM (SELECT client_user_id, request_no, log_no, status_value FROM Wasaeq.STATUS_LOG WHERE status_value IS NULL OR status_value NOT IN ('Submitted','Courier Assigned','Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered','Cancelled')) AS x) AS problems
    UNION ALL
    SELECT 'V3' AS check_id, 'RULE' AS kind, 'Account status is Pending/Active/Suspended/Rejected' AS rule_checked, (SELECT COUNT(*) FROM (SELECT user_id, account_status FROM Wasaeq.[USER] WHERE account_status IS NULL OR account_status NOT IN ('Pending','Active','Suspended','Rejected')) AS x) AS problems
    UNION ALL
    SELECT 'V4' AS check_id, 'RULE' AS kind, 'Attachment status is Pending/Verified/Rejected and type PDF/JPG/JPEG/PNG' AS rule_checked, (SELECT COUNT(*) FROM (SELECT client_user_id, request_no, attachment_no, verification_status, file_type FROM Wasaeq.ATTACHMENT WHERE verification_status NOT IN ('Pending','Verified','Rejected') OR file_type NOT IN ('PDF','JPG','JPEG','PNG') OR verification_status IS NULL OR file_type IS NULL) AS x) AS problems
    UNION ALL
    SELECT 'V5' AS check_id, 'RULE' AS kind, 'Courier duty status is Online/Offline' AS rule_checked, (SELECT COUNT(*) FROM (SELECT user_id, duty_status FROM Wasaeq.COURIER WHERE duty_status IS NULL OR duty_status NOT IN ('Online','Offline')) AS x) AS problems
    UNION ALL
    SELECT 'V6' AS check_id, 'RULE' AS kind, 'Payment status is one consistent set (Success/Failed/Pending/Refunded)' AS rule_checked, (SELECT COUNT(*) FROM (SELECT transaction_id, payment_status FROM Wasaeq.PAYMENT_TRANSACTION WHERE payment_status IS NULL OR payment_status NOT IN ('Success','Failed','Pending','Refunded')) AS x) AS problems
    UNION ALL
    SELECT 'V7' AS check_id, 'RULE' AS kind, 'Ticket status is Open/In Progress/Resolved/Closed' AS rule_checked, (SELECT COUNT(*) FROM (SELECT ticket_id, status FROM Wasaeq.SUPPORT_TICKET WHERE status IS NULL OR status NOT IN ('Open','In Progress','Resolved','Closed')) AS x) AS problems
    UNION ALL
    SELECT 'U1' AS check_id, 'RULE' AS kind, 'Every user is exactly one of Client / Courier / Admin' AS rule_checked, (SELECT COUNT(*) FROM (SELECT u.user_id FROM Wasaeq.[USER] u WHERE (SELECT COUNT(*) FROM Wasaeq.CLIENT c WHERE c.user_id=u.user_id)+(SELECT COUNT(*) FROM Wasaeq.COURIER c WHERE c.user_id=u.user_id)+(SELECT COUNT(*) FROM Wasaeq.ADMIN a WHERE a.user_id=u.user_id) <> 1) AS x) AS problems
    UNION ALL
    SELECT 'U2' AS check_id, 'RULE' AS kind, 'Demo accounts have a real password hash (not a placeholder)' AS rule_checked, (SELECT COUNT(*) FROM (SELECT user_id, username, password_hash FROM Wasaeq.[USER] WHERE password_hash LIKE 'HASH_PLACEHOLDER%' OR password_hash IS NULL OR password_hash = '') AS x) AS problems
    UNION ALL
    SELECT 'U3' AS check_id, 'RULE' AS kind, 'Usernames are unique' AS rule_checked, (SELECT COUNT(*) FROM (SELECT username, COUNT(*) AS n FROM Wasaeq.[USER] GROUP BY username HAVING COUNT(*) > 1) AS x) AS problems
    UNION ALL
    SELECT 'U4' AS check_id, 'RULE' AS kind, 'Active non-admin accounts were approved by an admin' AS rule_checked, (SELECT COUNT(*) FROM (SELECT u.user_id, u.account_status FROM Wasaeq.[USER] u WHERE u.account_status='Active' AND u.approved_by_admin_id IS NULL AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN a WHERE a.user_id=u.user_id)) AS x) AS problems
    UNION ALL
    SELECT 'U5' AS check_id, 'RULE' AS kind, 'National IDs are 14 digits' AS rule_checked, (SELECT COUNT(*) FROM (SELECT user_id, national_id FROM Wasaeq.CLIENT WHERE national_id IS NULL OR LEN(national_id) <> 14 OR national_id LIKE '%[^0-9]%') AS x) AS problems
    UNION ALL
    SELECT 'R1' AS check_id, 'RULE' AS kind, 'Total = document base fee + delivery tier extra fee' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.total_amount, d.base_fee, t.extra_fee FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id=r.doc_type_id JOIN Wasaeq.DELIVERY_SPEED_TIER t ON t.tier_id=r.tier_id WHERE r.total_amount <> d.base_fee + t.extra_fee) AS x) AS problems
    UNION ALL
    SELECT 'R2' AS check_id, 'RULE' AS kind, 'The agency really issues the requested document' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.agency_id, r.doc_type_id FROM Wasaeq.SERVICE_REQUEST r WHERE r.agency_id IS NULL OR NOT EXISTS (SELECT 1 FROM Wasaeq.AGENCY_DOCUMENT_TYPE ad WHERE ad.agency_id=r.agency_id AND ad.doc_type_id=r.doc_type_id)) AS x) AS problems
    UNION ALL
    SELECT 'R3' AS check_id, 'RULE' AS kind, 'Assigned courier is Active and covers the agency''s zone' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.courier_user_id, g.zone_id FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.GOV_AGENCY g ON g.agency_id=r.agency_id JOIN Wasaeq.[USER] u ON u.user_id=r.courier_user_id WHERE u.account_status<>'Active' OR NOT EXISTS (SELECT 1 FROM Wasaeq.COURIER_ZONE cz WHERE cz.courier_user_id=r.courier_user_id AND cz.zone_id=g.zone_id)) AS x) AS problems
    UNION ALL
    SELECT 'R4' AS check_id, 'RULE' AS kind, 'Submitted requests have no courier; later stages have one' AS rule_checked, (SELECT COUNT(*) FROM (SELECT client_user_id, request_no, current_status, courier_user_id FROM Wasaeq.SERVICE_REQUEST WHERE (current_status='Submitted' AND courier_user_id IS NOT NULL) OR (current_status NOT IN ('Submitted','Cancelled') AND courier_user_id IS NULL)) AS x) AS problems
    UNION ALL
    SELECT 'R5' AS check_id, 'RULE' AS kind, 'Courier assigned after the request was created' AS rule_checked, (SELECT COUNT(*) FROM (SELECT client_user_id, request_no, created_at, assigned_at FROM Wasaeq.SERVICE_REQUEST WHERE assigned_at < created_at OR (courier_user_id IS NOT NULL AND assigned_at IS NULL)) AS x) AS problems
    UNION ALL
    SELECT 'R6' AS check_id, 'RULE' AS kind, 'Delivery district is covered by a service zone' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.delivery_district, r.delivery_city FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE_DISTRICT d JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id=d.zone_id WHERE d.district=r.delivery_district AND z.city=r.delivery_city)) AS x) AS problems
    UNION ALL
    SELECT 'R8' AS check_id, 'RULE' AS kind, 'Request owner is an Active client' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, u.account_status FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.[USER] u ON u.user_id=r.client_user_id WHERE u.account_status <> 'Active') AS x) AS problems
    UNION ALL
    SELECT 'L1' AS check_id, 'RULE' AS kind, 'Every request has a status history' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.STATUS_LOG l WHERE l.client_user_id=r.client_user_id AND l.request_no=r.request_no)) AS x) AS problems
    UNION ALL
    SELECT 'L2' AS check_id, 'RULE' AS kind, 'The LAST log entry equals the request''s current status' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.current_status, l.status_value AS last_log FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.STATUS_LOG l ON l.client_user_id=r.client_user_id AND l.request_no=r.request_no WHERE l.log_no=(SELECT MAX(x.log_no) FROM Wasaeq.STATUS_LOG x WHERE x.client_user_id=r.client_user_id AND x.request_no=r.request_no) AND l.status_value<>r.current_status) AS x) AS problems
    UNION ALL
    SELECT 'L3' AS check_id, 'RULE' AS kind, 'Log #1 is ''Submitted'' at the request''s creation time' AS rule_checked, (SELECT COUNT(*) FROM (SELECT l.client_user_id, l.request_no, l.status_value, l.logged_at, r.created_at FROM Wasaeq.STATUS_LOG l JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=l.client_user_id AND r.request_no=l.request_no WHERE l.log_no=1 AND (l.status_value<>'Submitted' OR l.logged_at<>r.created_at)) AS x) AS problems
    UNION ALL
    SELECT 'L4' AS check_id, 'RULE' AS kind, 'Log numbers are 1,2,3... with no gaps' AS rule_checked, (SELECT COUNT(*) FROM (SELECT client_user_id, request_no, MAX(log_no) AS max_no, COUNT(*) AS n FROM Wasaeq.STATUS_LOG GROUP BY client_user_id, request_no HAVING MAX(log_no)<>COUNT(*)) AS x) AS problems
    UNION ALL
    SELECT 'L5' AS check_id, 'RULE' AS kind, 'Each log step moves forward in time and in the lifecycle' AS rule_checked, (SELECT COUNT(*) FROM (SELECT a.client_user_id, a.request_no, a.log_no, a.status_value, a.logged_at, b.status_value AS next_status, b.logged_at AS next_time FROM Wasaeq.STATUS_LOG a JOIN Wasaeq.STATUS_LOG b ON b.client_user_id=a.client_user_id AND b.request_no=a.request_no AND b.log_no=a.log_no+1 WHERE b.logged_at < a.logged_at OR (CASE b.status_value WHEN 'Submitted' THEN 0 WHEN 'Courier Assigned' THEN 1 WHEN 'Attachments Verified' THEN 2 WHEN 'At Registry Office' THEN 3 WHEN 'Document Issued' THEN 4 WHEN 'Out for Delivery' THEN 5 WHEN 'Delivered' THEN 6 WHEN 'Cancelled' THEN 99 END) <= (CASE a.status_value WHEN 'Submitted' THEN 0 WHEN 'Courier Assigned' THEN 1 WHEN 'Attachments Verified' THEN 2 WHEN 'At Registry Office' THEN 3 WHEN 'Document Issued' THEN 4 WHEN 'Out for Delivery' THEN 5 WHEN 'Delivered' THEN 6 WHEN 'Cancelled' THEN 99 END)) AS x) AS problems
    UNION ALL
    SELECT 'A1' AS check_id, 'RULE' AS kind, 'Attachment''s document = the request''s document' AS rule_checked, (SELECT COUNT(*) FROM (SELECT t.client_user_id, t.request_no, t.attachment_no, t.doc_type_id, r.doc_type_id AS request_doc FROM Wasaeq.ATTACHMENT t JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=t.client_user_id AND r.request_no=t.request_no WHERE t.doc_type_id<>r.doc_type_id) AS x) AS problems
    UNION ALL
    SELECT 'A2' AS check_id, 'RULE' AS kind, 'Every mandatory requirement has an attachment' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, q.requirement_no, q.description FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.DOCUMENT_REQUIREMENT q ON q.doc_type_id=r.doc_type_id AND q.is_mandatory=1 WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.ATTACHMENT t WHERE t.client_user_id=r.client_user_id AND t.request_no=r.request_no AND t.requirement_no=q.requirement_no)) AS x) AS problems
    UNION ALL
    SELECT 'A3' AS check_id, 'RULE' AS kind, 'After ''Attachments Verified'', no attachment is still Pending' AS rule_checked, (SELECT COUNT(*) FROM (SELECT t.client_user_id, t.request_no, t.attachment_no, t.verification_status, r.current_status FROM Wasaeq.ATTACHMENT t JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=t.client_user_id AND r.request_no=t.request_no WHERE r.current_status IN ('Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered') AND t.verification_status='Pending') AS x) AS problems
    UNION ALL
    SELECT 'P1' AS check_id, 'RULE' AS kind, 'Every request has a successful payment' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.current_status FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded'))) AS x) AS problems
    UNION ALL
    SELECT 'P2' AS check_id, 'RULE' AS kind, 'Successful payments add up to the request total' AS rule_checked, (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.total_amount, (SELECT SUM(p.amount) FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')) AS paid FROM Wasaeq.SERVICE_REQUEST r WHERE EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')) AND r.total_amount <> (SELECT SUM(p.amount) FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded'))) AS x) AS problems
    UNION ALL
    SELECT 'P3' AS check_id, 'RULE' AS kind, 'Payment happened on or after the request was created' AS rule_checked, (SELECT COUNT(*) FROM (SELECT p.transaction_id, p.paid_at, r.created_at FROM Wasaeq.PAYMENT_TRANSACTION p JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=p.client_user_id AND r.request_no=p.request_no WHERE p.paid_at < r.created_at) AS x) AS problems
    UNION ALL
    SELECT 'D1' AS check_id, 'RULE' AS kind, 'Delegation''s courier = the request''s courier' AS rule_checked, (SELECT COUNT(*) FROM (SELECT g.delegation_id, g.client_user_id, g.request_no, g.courier_user_id, r.courier_user_id AS request_courier FROM Wasaeq.LEGAL_DELEGATION g JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=g.client_user_id AND r.request_no=g.request_no WHERE r.courier_user_id IS NULL OR g.courier_user_id<>r.courier_user_id) AS x) AS problems
    UNION ALL
    SELECT 'F1' AS check_id, 'RULE' AS kind, 'Reviews only on Delivered requests, by the request''s client' AS rule_checked, (SELECT COUNT(*) FROM (SELECT f.review_id, f.client_user_id, f.request_no, r.current_status FROM Wasaeq.FEEDBACK_REVIEW f LEFT JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.request_no IS NULL OR r.current_status<>'Delivered') AS x) AS problems
    UNION ALL
    SELECT 'F2' AS check_id, 'RULE' AS kind, 'Courier rating = average of their reviews' AS rule_checked, (SELECT COUNT(*) FROM (SELECT c.user_id, c.rating, (SELECT AVG(CAST(f.rating_stars AS DECIMAL(5,2))) FROM Wasaeq.FEEDBACK_REVIEW f JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.courier_user_id=c.user_id) AS avg_reviews FROM Wasaeq.COURIER c WHERE ABS(ISNULL(c.rating,0) - ISNULL((SELECT AVG(CAST(f.rating_stars AS DECIMAL(5,2))) FROM Wasaeq.FEEDBACK_REVIEW f JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.courier_user_id=c.user_id),0)) > 0.01) AS x) AS problems
    UNION ALL
    SELECT 'T1' AS check_id, 'RULE' AS kind, 'A ticket''s request belongs to the ticket''s client' AS rule_checked, (SELECT COUNT(*) FROM (SELECT ticket_id, client_user_id, request_client_user_id, request_no FROM Wasaeq.SUPPORT_TICKET WHERE request_no IS NOT NULL AND request_client_user_id <> client_user_id) AS x) AS problems
    UNION ALL
    SELECT 'T2' AS check_id, 'RULE' AS kind, 'Resolved/Closed tickets have a resolver and time; open ones don''t' AS rule_checked, (SELECT COUNT(*) FROM (SELECT ticket_id, status, resolved_at, resolved_by_admin_id FROM Wasaeq.SUPPORT_TICKET WHERE (status IN ('Resolved','Closed') AND (resolved_at IS NULL OR resolved_by_admin_id IS NULL)) OR (status IN ('Open','In Progress') AND (resolved_at IS NOT NULL OR resolved_by_admin_id IS NOT NULL)) OR resolved_at < created_at) AS x) AS problems
    UNION ALL
    SELECT 'X1' AS check_id, 'RULE' AS kind, 'Dispatching admin is really an admin' AS rule_checked, (SELECT COUNT(*) FROM (SELECT client_user_id, request_no, dispatched_by_admin_id FROM Wasaeq.SERVICE_REQUEST r WHERE dispatched_by_admin_id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN a WHERE a.user_id=r.dispatched_by_admin_id)) AS x) AS problems
    UNION ALL
    SELECT 'W1', 'WARNING', 'Note: request numbers follow date order (the 8 "request 10" rows are older than requests 1-3)', (SELECT COUNT(*) FROM (SELECT r.client_user_id, r.request_no, r.created_at FROM Wasaeq.SERVICE_REQUEST r WHERE r.request_no <> (SELECT COUNT(*) FROM Wasaeq.SERVICE_REQUEST x WHERE x.client_user_id=r.client_user_id AND (x.created_at < r.created_at OR (x.created_at = r.created_at AND x.request_no <= r.request_no)))) AS x)
    UNION ALL
    SELECT 'W2', 'WARNING', 'Note: payment method is one the payment page offers (InstaPay/Fawry/Vodafone Cash are only in sample data)', (SELECT COUNT(*) FROM (SELECT transaction_id, payment_method FROM Wasaeq.PAYMENT_TRANSACTION WHERE payment_method NOT IN ('Credit Card','Local Debit Card','Digital Wallet')) AS x)
) AS checks
ORDER BY CASE kind WHEN 'RULE' THEN 0 ELSE 1 END, check_id;
GO

IF EXISTS (SELECT client_user_id, request_no, current_status FROM Wasaeq.SERVICE_REQUEST WHERE current_status IS NULL OR current_status NOT IN ('Submitted','Courier Assigned','Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered','Cancelled'))
    SELECT 'V1' AS broken_rule, * FROM (SELECT client_user_id, request_no, current_status FROM Wasaeq.SERVICE_REQUEST WHERE current_status IS NULL OR current_status NOT IN ('Submitted','Courier Assigned','Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered','Cancelled')) AS x;

IF EXISTS (SELECT client_user_id, request_no, log_no, status_value FROM Wasaeq.STATUS_LOG WHERE status_value IS NULL OR status_value NOT IN ('Submitted','Courier Assigned','Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered','Cancelled'))
    SELECT 'V2' AS broken_rule, * FROM (SELECT client_user_id, request_no, log_no, status_value FROM Wasaeq.STATUS_LOG WHERE status_value IS NULL OR status_value NOT IN ('Submitted','Courier Assigned','Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered','Cancelled')) AS x;

IF EXISTS (SELECT user_id, account_status FROM Wasaeq.[USER] WHERE account_status IS NULL OR account_status NOT IN ('Pending','Active','Suspended','Rejected'))
    SELECT 'V3' AS broken_rule, * FROM (SELECT user_id, account_status FROM Wasaeq.[USER] WHERE account_status IS NULL OR account_status NOT IN ('Pending','Active','Suspended','Rejected')) AS x;

IF EXISTS (SELECT client_user_id, request_no, attachment_no, verification_status, file_type FROM Wasaeq.ATTACHMENT WHERE verification_status NOT IN ('Pending','Verified','Rejected') OR file_type NOT IN ('PDF','JPG','JPEG','PNG') OR verification_status IS NULL OR file_type IS NULL)
    SELECT 'V4' AS broken_rule, * FROM (SELECT client_user_id, request_no, attachment_no, verification_status, file_type FROM Wasaeq.ATTACHMENT WHERE verification_status NOT IN ('Pending','Verified','Rejected') OR file_type NOT IN ('PDF','JPG','JPEG','PNG') OR verification_status IS NULL OR file_type IS NULL) AS x;

IF EXISTS (SELECT user_id, duty_status FROM Wasaeq.COURIER WHERE duty_status IS NULL OR duty_status NOT IN ('Online','Offline'))
    SELECT 'V5' AS broken_rule, * FROM (SELECT user_id, duty_status FROM Wasaeq.COURIER WHERE duty_status IS NULL OR duty_status NOT IN ('Online','Offline')) AS x;

IF EXISTS (SELECT transaction_id, payment_status FROM Wasaeq.PAYMENT_TRANSACTION WHERE payment_status IS NULL OR payment_status NOT IN ('Success','Failed','Pending','Refunded'))
    SELECT 'V6' AS broken_rule, * FROM (SELECT transaction_id, payment_status FROM Wasaeq.PAYMENT_TRANSACTION WHERE payment_status IS NULL OR payment_status NOT IN ('Success','Failed','Pending','Refunded')) AS x;

IF EXISTS (SELECT ticket_id, status FROM Wasaeq.SUPPORT_TICKET WHERE status IS NULL OR status NOT IN ('Open','In Progress','Resolved','Closed'))
    SELECT 'V7' AS broken_rule, * FROM (SELECT ticket_id, status FROM Wasaeq.SUPPORT_TICKET WHERE status IS NULL OR status NOT IN ('Open','In Progress','Resolved','Closed')) AS x;

IF EXISTS (SELECT u.user_id FROM Wasaeq.[USER] u WHERE (SELECT COUNT(*) FROM Wasaeq.CLIENT c WHERE c.user_id=u.user_id)+(SELECT COUNT(*) FROM Wasaeq.COURIER c WHERE c.user_id=u.user_id)+(SELECT COUNT(*) FROM Wasaeq.ADMIN a WHERE a.user_id=u.user_id) <> 1)
    SELECT 'U1' AS broken_rule, * FROM (SELECT u.user_id FROM Wasaeq.[USER] u WHERE (SELECT COUNT(*) FROM Wasaeq.CLIENT c WHERE c.user_id=u.user_id)+(SELECT COUNT(*) FROM Wasaeq.COURIER c WHERE c.user_id=u.user_id)+(SELECT COUNT(*) FROM Wasaeq.ADMIN a WHERE a.user_id=u.user_id) <> 1) AS x;

IF EXISTS (SELECT user_id, username, password_hash FROM Wasaeq.[USER] WHERE password_hash LIKE 'HASH_PLACEHOLDER%' OR password_hash IS NULL OR password_hash = '')
    SELECT 'U2' AS broken_rule, * FROM (SELECT user_id, username, password_hash FROM Wasaeq.[USER] WHERE password_hash LIKE 'HASH_PLACEHOLDER%' OR password_hash IS NULL OR password_hash = '') AS x;

IF EXISTS (SELECT username, COUNT(*) AS n FROM Wasaeq.[USER] GROUP BY username HAVING COUNT(*) > 1)
    SELECT 'U3' AS broken_rule, * FROM (SELECT username, COUNT(*) AS n FROM Wasaeq.[USER] GROUP BY username HAVING COUNT(*) > 1) AS x;

IF EXISTS (SELECT u.user_id, u.account_status FROM Wasaeq.[USER] u WHERE u.account_status='Active' AND u.approved_by_admin_id IS NULL AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN a WHERE a.user_id=u.user_id))
    SELECT 'U4' AS broken_rule, * FROM (SELECT u.user_id, u.account_status FROM Wasaeq.[USER] u WHERE u.account_status='Active' AND u.approved_by_admin_id IS NULL AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN a WHERE a.user_id=u.user_id)) AS x;

IF EXISTS (SELECT user_id, national_id FROM Wasaeq.CLIENT WHERE national_id IS NULL OR LEN(national_id) <> 14 OR national_id LIKE '%[^0-9]%')
    SELECT 'U5' AS broken_rule, * FROM (SELECT user_id, national_id FROM Wasaeq.CLIENT WHERE national_id IS NULL OR LEN(national_id) <> 14 OR national_id LIKE '%[^0-9]%') AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, r.total_amount, d.base_fee, t.extra_fee FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id=r.doc_type_id JOIN Wasaeq.DELIVERY_SPEED_TIER t ON t.tier_id=r.tier_id WHERE r.total_amount <> d.base_fee + t.extra_fee)
    SELECT 'R1' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, r.total_amount, d.base_fee, t.extra_fee FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.DOCUMENT_TYPE d ON d.doc_type_id=r.doc_type_id JOIN Wasaeq.DELIVERY_SPEED_TIER t ON t.tier_id=r.tier_id WHERE r.total_amount <> d.base_fee + t.extra_fee) AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, r.agency_id, r.doc_type_id FROM Wasaeq.SERVICE_REQUEST r WHERE r.agency_id IS NULL OR NOT EXISTS (SELECT 1 FROM Wasaeq.AGENCY_DOCUMENT_TYPE ad WHERE ad.agency_id=r.agency_id AND ad.doc_type_id=r.doc_type_id))
    SELECT 'R2' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, r.agency_id, r.doc_type_id FROM Wasaeq.SERVICE_REQUEST r WHERE r.agency_id IS NULL OR NOT EXISTS (SELECT 1 FROM Wasaeq.AGENCY_DOCUMENT_TYPE ad WHERE ad.agency_id=r.agency_id AND ad.doc_type_id=r.doc_type_id)) AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, r.courier_user_id, g.zone_id FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.GOV_AGENCY g ON g.agency_id=r.agency_id JOIN Wasaeq.[USER] u ON u.user_id=r.courier_user_id WHERE u.account_status<>'Active' OR NOT EXISTS (SELECT 1 FROM Wasaeq.COURIER_ZONE cz WHERE cz.courier_user_id=r.courier_user_id AND cz.zone_id=g.zone_id))
    SELECT 'R3' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, r.courier_user_id, g.zone_id FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.GOV_AGENCY g ON g.agency_id=r.agency_id JOIN Wasaeq.[USER] u ON u.user_id=r.courier_user_id WHERE u.account_status<>'Active' OR NOT EXISTS (SELECT 1 FROM Wasaeq.COURIER_ZONE cz WHERE cz.courier_user_id=r.courier_user_id AND cz.zone_id=g.zone_id)) AS x;

IF EXISTS (SELECT client_user_id, request_no, current_status, courier_user_id FROM Wasaeq.SERVICE_REQUEST WHERE (current_status='Submitted' AND courier_user_id IS NOT NULL) OR (current_status NOT IN ('Submitted','Cancelled') AND courier_user_id IS NULL))
    SELECT 'R4' AS broken_rule, * FROM (SELECT client_user_id, request_no, current_status, courier_user_id FROM Wasaeq.SERVICE_REQUEST WHERE (current_status='Submitted' AND courier_user_id IS NOT NULL) OR (current_status NOT IN ('Submitted','Cancelled') AND courier_user_id IS NULL)) AS x;

IF EXISTS (SELECT client_user_id, request_no, created_at, assigned_at FROM Wasaeq.SERVICE_REQUEST WHERE assigned_at < created_at OR (courier_user_id IS NOT NULL AND assigned_at IS NULL))
    SELECT 'R5' AS broken_rule, * FROM (SELECT client_user_id, request_no, created_at, assigned_at FROM Wasaeq.SERVICE_REQUEST WHERE assigned_at < created_at OR (courier_user_id IS NOT NULL AND assigned_at IS NULL)) AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, r.delivery_district, r.delivery_city FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE_DISTRICT d JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id=d.zone_id WHERE d.district=r.delivery_district AND z.city=r.delivery_city))
    SELECT 'R6' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, r.delivery_district, r.delivery_city FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.SERVICE_ZONE_DISTRICT d JOIN Wasaeq.SERVICE_ZONE z ON z.zone_id=d.zone_id WHERE d.district=r.delivery_district AND z.city=r.delivery_city)) AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, u.account_status FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.[USER] u ON u.user_id=r.client_user_id WHERE u.account_status <> 'Active')
    SELECT 'R8' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, u.account_status FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.[USER] u ON u.user_id=r.client_user_id WHERE u.account_status <> 'Active') AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.STATUS_LOG l WHERE l.client_user_id=r.client_user_id AND l.request_no=r.request_no))
    SELECT 'L1' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.STATUS_LOG l WHERE l.client_user_id=r.client_user_id AND l.request_no=r.request_no)) AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, r.current_status, l.status_value AS last_log FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.STATUS_LOG l ON l.client_user_id=r.client_user_id AND l.request_no=r.request_no WHERE l.log_no=(SELECT MAX(x.log_no) FROM Wasaeq.STATUS_LOG x WHERE x.client_user_id=r.client_user_id AND x.request_no=r.request_no) AND l.status_value<>r.current_status)
    SELECT 'L2' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, r.current_status, l.status_value AS last_log FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.STATUS_LOG l ON l.client_user_id=r.client_user_id AND l.request_no=r.request_no WHERE l.log_no=(SELECT MAX(x.log_no) FROM Wasaeq.STATUS_LOG x WHERE x.client_user_id=r.client_user_id AND x.request_no=r.request_no) AND l.status_value<>r.current_status) AS x;

IF EXISTS (SELECT l.client_user_id, l.request_no, l.status_value, l.logged_at, r.created_at FROM Wasaeq.STATUS_LOG l JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=l.client_user_id AND r.request_no=l.request_no WHERE l.log_no=1 AND (l.status_value<>'Submitted' OR l.logged_at<>r.created_at))
    SELECT 'L3' AS broken_rule, * FROM (SELECT l.client_user_id, l.request_no, l.status_value, l.logged_at, r.created_at FROM Wasaeq.STATUS_LOG l JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=l.client_user_id AND r.request_no=l.request_no WHERE l.log_no=1 AND (l.status_value<>'Submitted' OR l.logged_at<>r.created_at)) AS x;

IF EXISTS (SELECT client_user_id, request_no, MAX(log_no) AS max_no, COUNT(*) AS n FROM Wasaeq.STATUS_LOG GROUP BY client_user_id, request_no HAVING MAX(log_no)<>COUNT(*))
    SELECT 'L4' AS broken_rule, * FROM (SELECT client_user_id, request_no, MAX(log_no) AS max_no, COUNT(*) AS n FROM Wasaeq.STATUS_LOG GROUP BY client_user_id, request_no HAVING MAX(log_no)<>COUNT(*)) AS x;

IF EXISTS (SELECT a.client_user_id, a.request_no, a.log_no, a.status_value, a.logged_at, b.status_value AS next_status, b.logged_at AS next_time FROM Wasaeq.STATUS_LOG a JOIN Wasaeq.STATUS_LOG b ON b.client_user_id=a.client_user_id AND b.request_no=a.request_no AND b.log_no=a.log_no+1 WHERE b.logged_at < a.logged_at OR (CASE b.status_value WHEN 'Submitted' THEN 0 WHEN 'Courier Assigned' THEN 1 WHEN 'Attachments Verified' THEN 2 WHEN 'At Registry Office' THEN 3 WHEN 'Document Issued' THEN 4 WHEN 'Out for Delivery' THEN 5 WHEN 'Delivered' THEN 6 WHEN 'Cancelled' THEN 99 END) <= (CASE a.status_value WHEN 'Submitted' THEN 0 WHEN 'Courier Assigned' THEN 1 WHEN 'Attachments Verified' THEN 2 WHEN 'At Registry Office' THEN 3 WHEN 'Document Issued' THEN 4 WHEN 'Out for Delivery' THEN 5 WHEN 'Delivered' THEN 6 WHEN 'Cancelled' THEN 99 END))
    SELECT 'L5' AS broken_rule, * FROM (SELECT a.client_user_id, a.request_no, a.log_no, a.status_value, a.logged_at, b.status_value AS next_status, b.logged_at AS next_time FROM Wasaeq.STATUS_LOG a JOIN Wasaeq.STATUS_LOG b ON b.client_user_id=a.client_user_id AND b.request_no=a.request_no AND b.log_no=a.log_no+1 WHERE b.logged_at < a.logged_at OR (CASE b.status_value WHEN 'Submitted' THEN 0 WHEN 'Courier Assigned' THEN 1 WHEN 'Attachments Verified' THEN 2 WHEN 'At Registry Office' THEN 3 WHEN 'Document Issued' THEN 4 WHEN 'Out for Delivery' THEN 5 WHEN 'Delivered' THEN 6 WHEN 'Cancelled' THEN 99 END) <= (CASE a.status_value WHEN 'Submitted' THEN 0 WHEN 'Courier Assigned' THEN 1 WHEN 'Attachments Verified' THEN 2 WHEN 'At Registry Office' THEN 3 WHEN 'Document Issued' THEN 4 WHEN 'Out for Delivery' THEN 5 WHEN 'Delivered' THEN 6 WHEN 'Cancelled' THEN 99 END)) AS x;

IF EXISTS (SELECT t.client_user_id, t.request_no, t.attachment_no, t.doc_type_id, r.doc_type_id AS request_doc FROM Wasaeq.ATTACHMENT t JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=t.client_user_id AND r.request_no=t.request_no WHERE t.doc_type_id<>r.doc_type_id)
    SELECT 'A1' AS broken_rule, * FROM (SELECT t.client_user_id, t.request_no, t.attachment_no, t.doc_type_id, r.doc_type_id AS request_doc FROM Wasaeq.ATTACHMENT t JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=t.client_user_id AND r.request_no=t.request_no WHERE t.doc_type_id<>r.doc_type_id) AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, q.requirement_no, q.description FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.DOCUMENT_REQUIREMENT q ON q.doc_type_id=r.doc_type_id AND q.is_mandatory=1 WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.ATTACHMENT t WHERE t.client_user_id=r.client_user_id AND t.request_no=r.request_no AND t.requirement_no=q.requirement_no))
    SELECT 'A2' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, q.requirement_no, q.description FROM Wasaeq.SERVICE_REQUEST r JOIN Wasaeq.DOCUMENT_REQUIREMENT q ON q.doc_type_id=r.doc_type_id AND q.is_mandatory=1 WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.ATTACHMENT t WHERE t.client_user_id=r.client_user_id AND t.request_no=r.request_no AND t.requirement_no=q.requirement_no)) AS x;

IF EXISTS (SELECT t.client_user_id, t.request_no, t.attachment_no, t.verification_status, r.current_status FROM Wasaeq.ATTACHMENT t JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=t.client_user_id AND r.request_no=t.request_no WHERE r.current_status IN ('Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered') AND t.verification_status='Pending')
    SELECT 'A3' AS broken_rule, * FROM (SELECT t.client_user_id, t.request_no, t.attachment_no, t.verification_status, r.current_status FROM Wasaeq.ATTACHMENT t JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=t.client_user_id AND r.request_no=t.request_no WHERE r.current_status IN ('Attachments Verified','At Registry Office','Document Issued','Out for Delivery','Delivered') AND t.verification_status='Pending') AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, r.current_status FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')))
    SELECT 'P1' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, r.current_status FROM Wasaeq.SERVICE_REQUEST r WHERE NOT EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded'))) AS x;

IF EXISTS (SELECT r.client_user_id, r.request_no, r.total_amount, (SELECT SUM(p.amount) FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')) AS paid FROM Wasaeq.SERVICE_REQUEST r WHERE EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')) AND r.total_amount <> (SELECT SUM(p.amount) FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')))
    SELECT 'P2' AS broken_rule, * FROM (SELECT r.client_user_id, r.request_no, r.total_amount, (SELECT SUM(p.amount) FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')) AS paid FROM Wasaeq.SERVICE_REQUEST r WHERE EXISTS (SELECT 1 FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded')) AND r.total_amount <> (SELECT SUM(p.amount) FROM Wasaeq.PAYMENT_TRANSACTION p WHERE p.client_user_id=r.client_user_id AND p.request_no=r.request_no AND p.payment_status IN ('Success','Refunded'))) AS x;

IF EXISTS (SELECT p.transaction_id, p.paid_at, r.created_at FROM Wasaeq.PAYMENT_TRANSACTION p JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=p.client_user_id AND r.request_no=p.request_no WHERE p.paid_at < r.created_at)
    SELECT 'P3' AS broken_rule, * FROM (SELECT p.transaction_id, p.paid_at, r.created_at FROM Wasaeq.PAYMENT_TRANSACTION p JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=p.client_user_id AND r.request_no=p.request_no WHERE p.paid_at < r.created_at) AS x;

IF EXISTS (SELECT g.delegation_id, g.client_user_id, g.request_no, g.courier_user_id, r.courier_user_id AS request_courier FROM Wasaeq.LEGAL_DELEGATION g JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=g.client_user_id AND r.request_no=g.request_no WHERE r.courier_user_id IS NULL OR g.courier_user_id<>r.courier_user_id)
    SELECT 'D1' AS broken_rule, * FROM (SELECT g.delegation_id, g.client_user_id, g.request_no, g.courier_user_id, r.courier_user_id AS request_courier FROM Wasaeq.LEGAL_DELEGATION g JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=g.client_user_id AND r.request_no=g.request_no WHERE r.courier_user_id IS NULL OR g.courier_user_id<>r.courier_user_id) AS x;

IF EXISTS (SELECT f.review_id, f.client_user_id, f.request_no, r.current_status FROM Wasaeq.FEEDBACK_REVIEW f LEFT JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.request_no IS NULL OR r.current_status<>'Delivered')
    SELECT 'F1' AS broken_rule, * FROM (SELECT f.review_id, f.client_user_id, f.request_no, r.current_status FROM Wasaeq.FEEDBACK_REVIEW f LEFT JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.request_no IS NULL OR r.current_status<>'Delivered') AS x;

IF EXISTS (SELECT c.user_id, c.rating, (SELECT AVG(CAST(f.rating_stars AS DECIMAL(5,2))) FROM Wasaeq.FEEDBACK_REVIEW f JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.courier_user_id=c.user_id) AS avg_reviews FROM Wasaeq.COURIER c WHERE ABS(ISNULL(c.rating,0) - ISNULL((SELECT AVG(CAST(f.rating_stars AS DECIMAL(5,2))) FROM Wasaeq.FEEDBACK_REVIEW f JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.courier_user_id=c.user_id),0)) > 0.01)
    SELECT 'F2' AS broken_rule, * FROM (SELECT c.user_id, c.rating, (SELECT AVG(CAST(f.rating_stars AS DECIMAL(5,2))) FROM Wasaeq.FEEDBACK_REVIEW f JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.courier_user_id=c.user_id) AS avg_reviews FROM Wasaeq.COURIER c WHERE ABS(ISNULL(c.rating,0) - ISNULL((SELECT AVG(CAST(f.rating_stars AS DECIMAL(5,2))) FROM Wasaeq.FEEDBACK_REVIEW f JOIN Wasaeq.SERVICE_REQUEST r ON r.client_user_id=f.client_user_id AND r.request_no=f.request_no WHERE r.courier_user_id=c.user_id),0)) > 0.01) AS x;

IF EXISTS (SELECT ticket_id, client_user_id, request_client_user_id, request_no FROM Wasaeq.SUPPORT_TICKET WHERE request_no IS NOT NULL AND request_client_user_id <> client_user_id)
    SELECT 'T1' AS broken_rule, * FROM (SELECT ticket_id, client_user_id, request_client_user_id, request_no FROM Wasaeq.SUPPORT_TICKET WHERE request_no IS NOT NULL AND request_client_user_id <> client_user_id) AS x;

IF EXISTS (SELECT ticket_id, status, resolved_at, resolved_by_admin_id FROM Wasaeq.SUPPORT_TICKET WHERE (status IN ('Resolved','Closed') AND (resolved_at IS NULL OR resolved_by_admin_id IS NULL)) OR (status IN ('Open','In Progress') AND (resolved_at IS NOT NULL OR resolved_by_admin_id IS NOT NULL)) OR resolved_at < created_at)
    SELECT 'T2' AS broken_rule, * FROM (SELECT ticket_id, status, resolved_at, resolved_by_admin_id FROM Wasaeq.SUPPORT_TICKET WHERE (status IN ('Resolved','Closed') AND (resolved_at IS NULL OR resolved_by_admin_id IS NULL)) OR (status IN ('Open','In Progress') AND (resolved_at IS NOT NULL OR resolved_by_admin_id IS NOT NULL)) OR resolved_at < created_at) AS x;

IF EXISTS (SELECT client_user_id, request_no, dispatched_by_admin_id FROM Wasaeq.SERVICE_REQUEST r WHERE dispatched_by_admin_id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN a WHERE a.user_id=r.dispatched_by_admin_id))
    SELECT 'X1' AS broken_rule, * FROM (SELECT client_user_id, request_no, dispatched_by_admin_id FROM Wasaeq.SERVICE_REQUEST r WHERE dispatched_by_admin_id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Wasaeq.ADMIN a WHERE a.user_id=r.dispatched_by_admin_id)) AS x;

GO
