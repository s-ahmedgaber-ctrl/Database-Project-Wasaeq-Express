using Microsoft.Data.SqlClient;

namespace Wasaeq_Express_GUI.Data
{
    /// <summary>
    /// Saves a finished wizard draft as a real request:
    ///   SERVICE_REQUEST (status Submitted) + one ATTACHMENT per uploaded file + the first STATUS_LOG row.
    ///
    /// It runs INSIDE a transaction that the caller opens, so the payment page (Mariam) can save the
    /// payment in the SAME transaction:
    ///
    ///   Database.Transaction((con, tx) =>
    ///   {
    ///       int requestNo = RequestCreator.Create(draft, clientId, storageRoot, con, tx);
    ///       // INSERT INTO Wasaeq.PAYMENT_TRANSACTION ... (client_user_id = clientId, request_no = requestNo)
    ///   });
    ///
    /// If anything fails, everything is rolled back, so there is never a request without its payment.
    /// </summary>
    public static class RequestCreator
    {
        /// <summary>Folder (inside the project, NOT in wwwroot, so ID scans are not public) for uploaded files.</summary>
        public static string StorageRoot(IWebHostEnvironment env) => Path.Combine(env.ContentRootPath, "Uploads");

        /// <summary>Total fee from database prices: document base fee + delivery tier extra fee.</summary>
        public static (decimal BaseFee, decimal ExtraFee) GetFees(int docTypeId, int tierId)
        {
            var baseFee = Convert.ToDecimal(Database.Scalar(
                "SELECT base_fee FROM Wasaeq.DOCUMENT_TYPE WHERE doc_type_id = @d",
                Database.P("@d", docTypeId)) ?? throw new InvalidOperationException("Unknown document type."));
            var extraFee = Convert.ToDecimal(Database.Scalar(
                "SELECT extra_fee FROM Wasaeq.DELIVERY_SPEED_TIER WHERE tier_id = @t",
                Database.P("@t", tierId)) ?? throw new InvalidOperationException("Unknown delivery tier."));
            return (baseFee, extraFee);
        }

        /// <summary>Returns a message describing what is still missing, or null if the draft can be submitted.</summary>
        public static string? Validate(RequestDraft d)
        {
            if (!d.Step1Done) return "Choose a government agency and a document type (step 1).";
            if (!d.Step2Done) return "Enter the delivery address (step 2).";

            var offered = Database.Scalar(
                "SELECT COUNT(*) FROM Wasaeq.AGENCY_DOCUMENT_TYPE WHERE agency_id = @a AND doc_type_id = @d",
                Database.P("@a", d.AgencyId), Database.P("@d", d.DocTypeId));
            if (Convert.ToInt32(offered) == 0) return "This agency does not issue the selected document.";

            var mandatory = Database.Query(
                "SELECT requirement_no, description FROM Wasaeq.DOCUMENT_REQUIREMENT WHERE doc_type_id = @d AND is_mandatory = 1",
                Database.P("@d", d.DocTypeId));
            foreach (System.Data.DataRow r in mandatory.Rows)
            {
                int no = Convert.ToInt32(r["requirement_no"]);
                if (!d.Files.Any(f => f.RequirementNo == no && File.Exists(f.TempPath)))
                    return $"Upload the required attachment \"{r["description"]}\" (step 3).";
            }

            if (!d.TierId.HasValue) return "Choose a delivery service level (step 4).";
            return null;
        }

        /// <summary>Creates the request. Returns the new request_no.</summary>
        public static int Create(RequestDraft d, int clientId, string storageRoot, SqlConnection con, SqlTransaction tx)
        {
            var problem = Validate(d);
            if (problem != null) throw new InvalidOperationException(problem);

            // Total is recalculated from the database, never trusted from the browser
            var (baseFee, extraFee) = GetFees(d.DocTypeId!.Value, d.TierId!.Value);
            decimal total = baseFee + extraFee;

            // request_no restarts at 1 for each client (weak entity). The locks stop two
            // submissions at the same moment from getting the same number.
            int requestNo = Convert.ToInt32(Scalar(con, tx, @"
                SELECT ISNULL(MAX(request_no), 0) + 1
                FROM Wasaeq.SERVICE_REQUEST WITH (UPDLOCK, HOLDLOCK)
                WHERE client_user_id = @c",
                new SqlParameter("@c", clientId)));

            Exec(con, tx, @"
                INSERT INTO Wasaeq.SERVICE_REQUEST
                    (client_user_id, request_no, created_at, current_status,
                     delivery_street, delivery_district, delivery_city, total_amount,
                     doc_type_id, tier_id, agency_id, courier_user_id, assigned_at, dispatched_by_admin_id)
                VALUES
                    (@c, @n, GETDATE(), 'Submitted',
                     @street, @district, @city, @total,
                     @doc, @tier, @agency, NULL, NULL, NULL)",
                new SqlParameter("@c", clientId),
                new SqlParameter("@n", requestNo),
                new SqlParameter("@street", d.Street!.Trim()),
                new SqlParameter("@district", d.District!.Trim()),
                new SqlParameter("@city", d.City!.Trim()),
                new SqlParameter("@total", total),
                new SqlParameter("@doc", d.DocTypeId),
                new SqlParameter("@tier", d.TierId),
                new SqlParameter("@agency", d.AgencyId));

            // Attachments: move each file from the draft folder to Uploads/R018-04/attachment_1.pdf
            string code = $"R{clientId:000}-{requestNo:00}";
            string folder = Path.Combine(storageRoot, code);
            Directory.CreateDirectory(folder);

            int attachmentNo = 0;
            foreach (var f in d.Files.OrderBy(f => f.RequirementNo))
            {
                if (!File.Exists(f.TempPath)) continue;
                attachmentNo++;
                string fileName = $"attachment_{attachmentNo}{Path.GetExtension(f.TempPath).ToLowerInvariant()}";

                Exec(con, tx, @"
                    INSERT INTO Wasaeq.ATTACHMENT
                        (client_user_id, request_no, attachment_no, file_path, file_type,
                         uploaded_at, verification_status, doc_type_id, requirement_no)
                    VALUES (@c, @n, @a, @path, @type, GETDATE(), 'Pending', @doc, @req)",
                    new SqlParameter("@c", clientId),
                    new SqlParameter("@n", requestNo),
                    new SqlParameter("@a", attachmentNo),
                    new SqlParameter("@path", $"uploads/{code}/{fileName}"),   // same format as the sample data
                    new SqlParameter("@type", f.FileType),
                    new SqlParameter("@doc", d.DocTypeId),
                    new SqlParameter("@req", f.RequirementNo));

                File.Copy(f.TempPath, Path.Combine(folder, fileName), overwrite: true);
            }

            // First entry of the status history
            Exec(con, tx, @"
                INSERT INTO Wasaeq.STATUS_LOG
                    (client_user_id, request_no, log_no, status_value, logged_at, notes, logged_by_user_id)
                VALUES (@c, @n, 1, 'Submitted', GETDATE(), 'Request submitted online.', @c)",
                new SqlParameter("@c", clientId),
                new SqlParameter("@n", requestNo));

            return requestNo;
        }

        /// <summary>Deletes the draft's temporary files (call after the request is created or cancelled).</summary>
        public static void DeleteDraftFiles(RequestDraft d, string storageRoot)
        {
            var dir = Path.Combine(storageRoot, "drafts", d.DraftId);
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }

        private static int Exec(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using var cmd = new SqlCommand(sql, con, tx);
            cmd.Parameters.AddRange(ps);
            return cmd.ExecuteNonQuery();
        }

        private static object? Scalar(SqlConnection con, SqlTransaction tx, string sql, params SqlParameter[] ps)
        {
            using var cmd = new SqlCommand(sql, con, tx);
            cmd.Parameters.AddRange(ps);
            return cmd.ExecuteScalar();
        }
    }
}
