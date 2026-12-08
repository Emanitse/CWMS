Imports System.Data.SqlClient
Imports System.Drawing.Drawing2D
Imports System.Runtime.InteropServices

Public Class Dashboard
    Private queuePanel As Panel
    Private queueHeader As Label
    Private flowQueueList As FlowLayoutPanel
    Private allSlotsFull As Boolean = False
    Private currentBusinessDate As Date = Date.Today
    Private isModalDialogOpen As Boolean = False
    Private staffAvailablePopupTimer As Timer
    Private isStaffAssignPopupShowing As Boolean = False
    Private dismissedAssignUntil As New Dictionary(Of String, DateTime)(StringComparer.OrdinalIgnoreCase)
    Private receiptEligibleTransactions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private knownQueueTransactions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private knownWaitingTransactions As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    Private hasLoadedSlotsOnce As Boolean = False

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        Me.ActiveControl = Nothing
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        Dim keyCode As Keys = keyData And Keys.KeyCode
        If keyCode = Keys.Up OrElse keyCode = Keys.Down OrElse keyCode = Keys.Left OrElse keyCode = Keys.Right Then
            If Me.ActiveControl Is Nothing OrElse Not (TypeOf Me.ActiveControl Is Button) Then
                Button7.Focus()
            End If
        End If
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function

    Private Function IsQueueEntryUnassigned(ByVal entry As QueueEntryInfo) As Boolean
        If entry Is Nothing Then Return True
        Dim sid As String = If(entry.StaffId, "").Trim()
        Return String.IsNullOrWhiteSpace(sid) OrElse
               String.Equals(sid, "QUEUE", StringComparison.OrdinalIgnoreCase)
    End Function

    Private Class QueueEntryInfo
        Public Property TRNumber As String
        Public Property VID As String
        Public Property StaffId As String
        Public Property SlotNumber As String
        Public Property PlateNumber As String
        Public Property StaffName As String
        Public Property Status As String
    End Class

    Private NotInheritable Class StaffChoiceItem
        Public Property StaffId As String
        Public Property DisplayText As String

        Public Overrides Function ToString() As String
            Return DisplayText
        End Function
    End Class

    Private Sub RoundCorners(pb As PictureBox, radius As Integer)
        If pb.Width <= 0 OrElse pb.Height <= 0 Then Return

        Dim path As New GraphicsPath()
        path.StartFigure()
        path.AddArc(0, 0, radius, radius, 180, 90)
        path.AddArc(pb.Width - radius, 0, radius, radius, 270, 90)
        path.AddArc(pb.Width - radius, pb.Height - radius, radius, radius, 0, 90)
        path.AddArc(0, pb.Height - radius, radius, radius, 90, 90)
        path.CloseFigure()

        If pb.Region IsNot Nothing Then
            pb.Region.Dispose()
        End If
        pb.Region = New Region(path)
    End Sub

    Private Sub PictureBox1_Resize(sender As Object, e As EventArgs) Handles PictureBox1.Resize
        RoundCorners(PictureBox1, 20)
    End Sub

    Private Sub PictureBox2_Resize(sender As Object, e As EventArgs) Handles PictureBox2.Resize
        RoundCorners(PictureBox2, 20)
    End Sub

    <DllImport("Gdi32.dll", EntryPoint:="CreateRoundRectRgn")>
    Private Shared Function CreateRoundRectRgn(
        ByVal nLeftRect As Integer,
        ByVal nTopRect As Integer,
        ByVal nRightRect As Integer,
        ByVal nBottomRect As Integer,
        ByVal nWidthEllipse As Integer,
        ByVal nHeightEllipse As Integer) As IntPtr
    End Function

    Private Sub EnsureConnectionOpen()
        If sqlconn Is Nothing Then
            Connect()
        ElseIf sqlconn.State = ConnectionState.Closed Then
            sqlconn.Open()
        End If
    End Sub

    Private Sub EnsureStagedQueueTableExists()
        EnsureConnectionOpen()
        Dim sql As String = "
            IF OBJECT_ID('dbo.Staged_Queue_Transactions', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Staged_Queue_Transactions (
                    TRNumber VARCHAR(50) NOT NULL PRIMARY KEY,
                    VID VARCHAR(50) NOT NULL,
                    CID VARCHAR(50) NOT NULL,
                    TotalService INT NOT NULL,
                    TotalAmount DECIMAL(18,2) NOT NULL,
                    AmountReceived DECIMAL(18,2) NOT NULL,
                    ChangeAmount DECIMAL(18,2) NOT NULL,
                    NetAmount DECIMAL(18,2) NOT NULL,
                    UserStamp VARCHAR(100) NULL,
                    ServicesJson NVARCHAR(MAX) NOT NULL,
                    ShowReceiptOnSlot BIT NOT NULL DEFAULT 1,
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
                );
            END
            ELSE IF COL_LENGTH('dbo.Staged_Queue_Transactions', 'ShowReceiptOnSlot') IS NULL
            BEGIN
                ALTER TABLE dbo.Staged_Queue_Transactions
                ADD ShowReceiptOnSlot BIT NOT NULL DEFAULT 1;
            END;"
        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub InitializeStaffAvailableWatcher()
        If staffAvailablePopupTimer IsNot Nothing Then Return

        staffAvailablePopupTimer = New Timer With {
            .Interval = 3000
        }
        AddHandler staffAvailablePopupTimer.Tick, AddressOf StaffAvailablePopupTimer_Tick
        staffAvailablePopupTimer.Start()
    End Sub

    Private Sub StaffAvailablePopupTimer_Tick(sender As Object, e As EventArgs)
        If isModalDialogOpen OrElse isStaffAssignPopupShowing OrElse Me.IsDisposed OrElse Not Me.Visible Then
            Return
        End If

        Try
            LoadQueuedCustomers()

            Dim waitingEntry As QueueEntryInfo = GetNextUnassignedQueuedEntry()
            If waitingEntry Is Nothing Then Return

            Dim snoozeUntil As DateTime
            If Not String.IsNullOrWhiteSpace(waitingEntry.TRNumber) AndAlso
               dismissedAssignUntil.TryGetValue(waitingEntry.TRNumber, snoozeUntil) Then
                If DateTime.Now < snoozeUntil Then
                    Return
                Else
                    dismissedAssignUntil.Remove(waitingEntry.TRNumber)
                End If
            End If

            Dim availableStaff As List(Of StaffChoiceItem) = GetAvailableStaffList()
            If availableStaff.Count = 0 Then Return

            ShowAvailableStaffAssignmentPopup(waitingEntry, availableStaff, allowAutoSnooze:=True)
        Catch
        End Try
    End Sub

    Private Function GetNextUnassignedQueuedEntry() As QueueEntryInfo
        EnsureConnectionOpen()

        Dim sql As String = "
            SELECT TOP 1
                SP.TRNumber,
                SP.VID,
                ISNULL(CAST(SP.Staffid AS VARCHAR(50)), '') AS StaffId,
                ISNULL(SP.SlotNumber, 'Queue') AS SlotNumber,
                ISNULL(SP.Status, '') AS Status,
                ISNULL(D.plateNumber, '') AS PlateNumber,
                LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS StaffName
            FROM Service_progress AS SP
            LEFT JOIN vehicle_reg AS D ON D.rec = SP.VID
            LEFT JOIN Staff_Tbl AS C ON C.Staffid = SP.Staffid
            WHERE SP.Status IN ('On Progress', 'On going', 'On Queue', 'Waiting')
              AND (SP.Staffid IS NULL OR LTRIM(RTRIM(CAST(SP.Staffid AS VARCHAR(50)))) IN ('', 'QUEUE'))
            ORDER BY SP.TRNumber ASC;"

        Using cmd As New SqlCommand(sql, sqlconn)
            Using reader As SqlDataReader = cmd.ExecuteReader()
                If reader.Read() Then
                    Return New QueueEntryInfo With {
                        .TRNumber = reader("TRNumber").ToString().Trim(),
                        .VID = reader("VID").ToString().Trim(),
                        .StaffId = reader("Staffid").ToString().Trim(),
                        .SlotNumber = reader("SlotNumber").ToString().Trim(),
                        .Status = reader("Status").ToString().Trim(),
                        .PlateNumber = reader("PlateNumber").ToString().Trim(),
                        .StaffName = reader("StaffName").ToString().Trim()
                    }
                End If
            End Using
        End Using

        Return Nothing
    End Function

    Private Function GetAvailableStaffList() As List(Of StaffChoiceItem)
        EnsureConnectionOpen()

        Dim availStaff As New List(Of StaffChoiceItem)()
        Dim staffSql As String = "
            WITH LatestLogs AS (
                SELECT E.staff_id, E.T_stat,
                       ROW_NUMBER() OVER (PARTITION BY E.staff_id ORDER BY E.Timelog DESC, E.Rec DESC) AS rn
                FROM Emp_logs AS E
                WHERE E.T_date = CAST(GETDATE() AS date)
            )
            SELECT S.Staffid, S.Fname, S.Lname, S.Extension
            FROM LatestLogs AS LL
            INNER JOIN Staff_Tbl AS S ON S.Staffid = LL.staff_id
            WHERE LL.rn = 1
              AND LL.T_stat = 'IN'
              AND LOWER(LTRIM(RTRIM(ISNULL(S.Status, '')))) NOT IN ('resigned', 'resign')
              AND NOT EXISTS (
                  SELECT 1
                  FROM Service_progress AS SP
                  WHERE SP.Staffid = S.Staffid
                    AND SP.Status IN ('On Progress', 'On going', 'On Queue', 'Waiting')
              )
            ORDER BY S.Fname, S.Lname;"

        Using cmd As New SqlCommand(staffSql, sqlconn)
            Using reader As SqlDataReader = cmd.ExecuteReader()
                While reader.Read()
                    Dim sid As String = reader("Staffid").ToString().Trim()
                    Dim fullName As String = String.Join(" ", {
                        reader("Fname").ToString().Trim(),
                        reader("Lname").ToString().Trim(),
                        reader("Extension").ToString().Trim()
                    }.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))

                    availStaff.Add(New StaffChoiceItem With {
                        .StaffId = sid,
                        .DisplayText = $"{sid} - {fullName}"
                    })
                End While
            End Using
        End Using

        Return availStaff
    End Function

    Private Function GetAvailableSlotNames(Optional ByVal excludeSlot As String = "") As List(Of String)
        EnsureConnectionOpen()
        Dim slots As New List(Of String)()

        Dim sql As String = "SELECT Slot FROM slot_tbl WHERE Status = 'Available' ORDER BY Slot ASC"
        Using cmd As New SqlCommand(sql, sqlconn)
            Using reader As SqlDataReader = cmd.ExecuteReader()
                While reader.Read()
                    Dim sName As String = reader("Slot").ToString().Trim()
                    If Not String.IsNullOrWhiteSpace(sName) AndAlso
                       Not String.Equals(sName, excludeSlot, StringComparison.OrdinalIgnoreCase) Then
                        slots.Add(sName)
                    End If
                End While
            End Using
        End Using

        Return slots
    End Function

    Private Function PromptAvailableSlotForQueue(ByVal plateDisplay As String,
                                                 ByVal trNumber As String,
                                                 ByVal availableSlots As List(Of String)) As String
        If availableSlots Is Nothing OrElse availableSlots.Count = 0 Then Return Nothing

        isModalDialogOpen = True
        Try
            Using dlg As New Form()
                dlg.Text = "Select Slot Available"
                dlg.Size = New Size(360, 195)
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False

                Dim lblInfo As New Label With {
                    .Text = $"Vehicle [{plateDisplay}] (TR: {trNumber})",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                    .Location = New Point(16, 14),
                    .Size = New Size(320, 22)
                }

                Dim lblPrompt As New Label With {
                    .Text = "Select slot available:",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(16, 38),
                    .Size = New Size(320, 22)
                }

                Dim cmbSlot As New ComboBox With {
                    .DropDownStyle = ComboBoxStyle.DropDownList,
                    .Font = New Font("Segoe UI", 9.5F, FontStyle.Regular),
                    .Location = New Point(16, 64),
                    .Size = New Size(316, 28)
                }

                For Each sName In availableSlots
                    cmbSlot.Items.Add(sName)
                Next
                cmbSlot.SelectedIndex = 0

                Dim btnOk As New System.Windows.Forms.Button With {
                    .Text = "Select Slot",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                    .Location = New Point(132, 110),
                    .Size = New Size(104, 32),
                    .BackColor = Color.FromArgb(185, 211, 238),
                    .DialogResult = DialogResult.OK
                }

                Dim btnCancel As New System.Windows.Forms.Button With {
                    .Text = "Cancel",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(244, 110),
                    .Size = New Size(88, 32),
                    .DialogResult = DialogResult.Cancel
                }

                dlg.Controls.Add(lblInfo)
                dlg.Controls.Add(lblPrompt)
                dlg.Controls.Add(cmbSlot)
                dlg.Controls.Add(btnOk)
                dlg.Controls.Add(btnCancel)
                dlg.AcceptButton = btnOk
                dlg.CancelButton = btnCancel

                If dlg.ShowDialog(Me) <> DialogResult.OK OrElse cmbSlot.SelectedItem Is Nothing Then
                    Return Nothing
                End If

                Return cmbSlot.SelectedItem.ToString().Trim()
            End Using
        Finally
            isModalDialogOpen = False
        End Try
    End Function

    Private Sub ShowAvailableStaffAssignmentPopup(ByVal entry As QueueEntryInfo,
                                                 ByVal availableStaff As List(Of StaffChoiceItem),
                                                 Optional ByVal allowAutoSnooze As Boolean = True)
        If isStaffAssignPopupShowing OrElse availableStaff Is Nothing OrElse availableStaff.Count = 0 Then Return

        isStaffAssignPopupShowing = True
        isModalDialogOpen = True

        Try
            Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(entry.PlateNumber), "VID " & entry.VID, entry.PlateNumber)
            Dim isAlreadyInSlot As Boolean = Not String.IsNullOrWhiteSpace(entry.SlotNumber) AndAlso
                                             Not String.Equals(entry.SlotNumber, "Queue", StringComparison.OrdinalIgnoreCase)

            Dim otherAvailableSlots As List(Of String) = GetAvailableSlotNames(excludeSlot:=If(isAlreadyInSlot, entry.SlotNumber, ""))
            Dim firstOpenSlot As String = GetFirstAvailableSlot()

            Using dlg As New Form()
                dlg.Text = "Available Staff Ready to Assign"
                dlg.Size = New Size(420, 265)
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False
                dlg.TopMost = True

                Dim locationText As String = If(isAlreadyInSlot, $"waiting in {entry.SlotNumber}", "waiting in Queue")
                Dim lblHeader As New Label With {
                    .Text = $"Staff available for [{plateDisplay}] ({locationText}, TR: {entry.TRNumber})",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                    .Location = New Point(16, 14),
                    .Size = New Size(380, 34)
                }

                Dim lblList As New Label With {
                    .Text = "Choose an available staff member:",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(16, 52),
                    .Size = New Size(380, 20)
                }

                Dim cmbStaff As New ComboBox With {
                    .DropDownStyle = ComboBoxStyle.DropDownList,
                    .Font = New Font("Segoe UI", 9.5F, FontStyle.Regular),
                    .Location = New Point(16, 76),
                    .Size = New Size(376, 28)
                }

                For Each item In availableStaff
                    cmbStaff.Items.Add(item)
                Next
                cmbStaff.SelectedIndex = 0

                Dim lblSlotOption As New Label With {
                    .Text = "Slot placement:",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(16, 112),
                    .Size = New Size(105, 22)
                }

                Dim cmbSlotTarget As New ComboBox With {
                    .DropDownStyle = ComboBoxStyle.DropDownList,
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(124, 110),
                    .Size = New Size(268, 26)
                }

                If isAlreadyInSlot Then
                    cmbSlotTarget.Items.Add($"Keep in {entry.SlotNumber}")
                    For Each sName In otherAvailableSlots
                        cmbSlotTarget.Items.Add($"Move to {sName}")
                    Next
                Else
                    If Not String.IsNullOrWhiteSpace(firstOpenSlot) Then
                        cmbSlotTarget.Items.Add($"Move to {firstOpenSlot}")
                    End If
                    cmbSlotTarget.Items.Add("Keep in Queue")
                End If
                cmbSlotTarget.SelectedIndex = 0

                Dim btnAssign As New System.Windows.Forms.Button With {
                    .Text = "Assign Staff",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                    .Location = New Point(196, 168),
                    .Size = New Size(108, 34),
                    .BackColor = Color.FromArgb(185, 211, 238),
                    .DialogResult = DialogResult.OK
                }

                Dim btnLater As New System.Windows.Forms.Button With {
                    .Text = "Later",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(310, 168),
                    .Size = New Size(82, 34),
                    .DialogResult = DialogResult.Cancel
                }

                dlg.Controls.Add(lblHeader)
                dlg.Controls.Add(lblList)
                dlg.Controls.Add(cmbStaff)
                dlg.Controls.Add(lblSlotOption)
                dlg.Controls.Add(cmbSlotTarget)
                dlg.Controls.Add(btnAssign)
                dlg.Controls.Add(btnLater)
                dlg.AcceptButton = btnAssign
                dlg.CancelButton = btnLater

                If dlg.ShowDialog(Me) = DialogResult.OK AndAlso cmbStaff.SelectedItem IsNot Nothing Then
                    If Not String.IsNullOrWhiteSpace(entry.TRNumber) Then
                        dismissedAssignUntil.Remove(entry.TRNumber)
                    End If

                    Dim chosenStaff As StaffChoiceItem = DirectCast(cmbStaff.SelectedItem, StaffChoiceItem)
                    Dim chosenOption As String = If(cmbSlotTarget.SelectedItem IsNot Nothing, cmbSlotTarget.SelectedItem.ToString(), "")
                    entry.StaffId = chosenStaff.StaffId

                    If chosenOption.StartsWith("Move to ", StringComparison.OrdinalIgnoreCase) Then
                        Dim targetSlotName As String = chosenOption.Substring("Move to ".Length).Trim()
                        If isAlreadyInSlot AndAlso Not String.Equals(targetSlotName, entry.SlotNumber, StringComparison.OrdinalIgnoreCase) Then
                            updateslot(entry.SlotNumber)
                        End If
                        AssignSpecificQueueEntryToSlot(entry, targetSlotName)
                    ElseIf isAlreadyInSlot Then
                        AssignStaffToSlotEntry(entry, chosenStaff.StaffId)
                    Else
                        AssignStaffToQueuedEntryOnly(entry, chosenStaff.StaffId)
                    End If

                    loadslots()
                    If Application.OpenForms().OfType(Of Transaction)().Any() Then
                        Transaction.readavailablestaff()
                        Transaction.readslotavailable()
                        Transaction.readvehicle()
                    End If
                ElseIf allowAutoSnooze AndAlso Not String.IsNullOrWhiteSpace(entry.TRNumber) Then
                    dismissedAssignUntil(entry.TRNumber) = DateTime.Now.AddSeconds(60)
                End If
            End Using
        Finally
            isModalDialogOpen = False
            isStaffAssignPopupShowing = False
        End Try
    End Sub

    Private Sub SlotAssignStaffButton_Click(sender As Object, e As EventArgs)
        Dim btn As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim targetSlotName As String = If(btn.AccessibleDescription, "").Trim()
        If String.IsNullOrWhiteSpace(targetSlotName) Then Return

        EnsureConnectionOpen()
        Dim entry As QueueEntryInfo = Nothing
        Dim sql As String = "
            SELECT TOP 1
                SP.TRNumber,
                SP.VID,
                ISNULL(CAST(SP.Staffid AS VARCHAR(50)), '') AS StaffId,
                ISNULL(SP.SlotNumber, '') AS SlotNumber,
                ISNULL(SP.Status, '') AS Status,
                ISNULL(D.plateNumber, '') AS PlateNumber
            FROM Service_progress AS SP
            LEFT JOIN vehicle_reg AS D ON D.rec = SP.VID
            WHERE SP.SlotNumber = @SlotNumber
              AND SP.Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.Parameters.AddWithValue("@SlotNumber", targetSlotName)
            Using reader As SqlDataReader = cmd.ExecuteReader()
                If reader.Read() Then
                    entry = New QueueEntryInfo With {
                        .TRNumber = reader("TRNumber").ToString().Trim(),
                        .VID = reader("VID").ToString().Trim(),
                        .StaffId = reader("Staffid").ToString().Trim(),
                        .SlotNumber = reader("SlotNumber").ToString().Trim(),
                        .Status = reader("Status").ToString().Trim(),
                        .PlateNumber = reader("PlateNumber").ToString().Trim()
                    }
                End If
            End Using
        End Using

        If entry Is Nothing Then
            MessageBox.Show("No active service record found for " & targetSlotName, "Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim availStaff As List(Of StaffChoiceItem) = GetAvailableStaffList()
        If availStaff.Count = 0 Then
            MessageBox.Show("No staff members are currently available.", "No Available Staff", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        ShowAvailableStaffAssignmentPopup(entry, availStaff, allowAutoSnooze:=False)
    End Sub

    Private Sub SlotShowReceiptButton_Click(sender As Object, e As EventArgs)
        Dim btn As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim targetTrNumber As String = If(btn.AccessibleDescription, "").Trim()
        If String.IsNullOrWhiteSpace(targetTrNumber) Then Return

        If Not receiptEligibleTransactions.Contains(targetTrNumber) Then Return

        Try
            EnsureConnectionOpen()
            EnsureStagedQueueTableExists()

            Using hasStagedCmd As New SqlCommand("SELECT COUNT(*) FROM Staged_Queue_Transactions WHERE TRNumber = @TRNumber;", sqlconn)
                hasStagedCmd.Parameters.AddWithValue("@TRNumber", targetTrNumber)
                If Convert.ToInt32(hasStagedCmd.ExecuteScalar()) > 0 Then
                    Using spStaffCmd As New SqlCommand("SELECT TOP 1 ISNULL(CAST(Staffid AS VARCHAR(50)), '') FROM Service_progress WHERE TRNumber = @TRNumber AND Status IN ('On Progress', 'On going', 'Waiting');", sqlconn)
                        spStaffCmd.Parameters.AddWithValue("@TRNumber", targetTrNumber)
                        Dim staffObj = spStaffCmd.ExecuteScalar()
                        Dim assignedStaff As String = If(staffObj IsNot Nothing AndAlso Not IsDBNull(staffObj), staffObj.ToString().Trim(), "")
                        If Not String.IsNullOrWhiteSpace(assignedStaff) AndAlso
                           Not String.Equals(assignedStaff, "QUEUE", StringComparison.OrdinalIgnoreCase) Then
                            CommitStagedTransactionToMainTables(targetTrNumber, assignedStaff)
                        End If
                    End Using
                End If
            End Using

            isModalDialogOpen = True
            Try
                TransactionReceipt.ShowReceiptForTransaction(targetTrNumber, Me)
            Finally
                isModalDialogOpen = False
            End Try
        Catch ex As Exception
            MessageBox.Show("Unable to show receipt: " & ex.Message, "Receipt Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub SlotCancelWaitingButton_Click(sender As Object, e As EventArgs)
        Dim btn As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim targetSlotName As String = If(btn.AccessibleDescription, "").Trim()
        If String.IsNullOrWhiteSpace(targetSlotName) Then Return

        Dim confirm = MessageBox.Show(
            $"Cancel the customer in {targetSlotName} waiting for staff and set {targetSlotName} to Available?",
            "Confirm Cancel Slot",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning)

        If confirm <> DialogResult.Yes Then Return

        Try
            CancelSlotWaitingEntry(targetSlotName)
            loadslots()

            If Application.OpenForms().OfType(Of Transaction)().Any() Then
                Transaction.readavailablestaff()
                Transaction.readslotavailable()
                Transaction.readvehicle()
            End If

            MessageBox.Show($"{targetSlotName} has been cancelled and is now Available.", "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show("Error cancelling slot entry: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub CancelSlotWaitingEntry(ByVal slotNumber As String)
        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        Dim trNumbers As New List(Of String)()
        Dim selectSql As String = "
            SELECT DISTINCT TRNumber
            FROM Service_progress
            WHERE SlotNumber = @SlotNumber
              AND Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmdSel As New SqlCommand(selectSql, sqlconn)
            cmdSel.Parameters.AddWithValue("@SlotNumber", slotNumber)
            Using reader As SqlDataReader = cmdSel.ExecuteReader()
                While reader.Read()
                    Dim tr As String = reader("TRNumber").ToString().Trim()
                    If Not String.IsNullOrWhiteSpace(tr) Then
                        trNumbers.Add(tr)
                    End If
                End While
            End Using
        End Using

        Dim spSql As String = "
            UPDATE Service_progress
            SET Status = 'Cancelled'
            WHERE SlotNumber = @SlotNumber
              AND Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmdSp As New SqlCommand(spSql, sqlconn)
            cmdSp.Parameters.AddWithValue("@SlotNumber", slotNumber)
            cmdSp.ExecuteNonQuery()
        End Using

        Dim colSql As String = "
            SELECT TOP 1 COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'Transaction_tbl'
              AND LOWER(COLUMN_NAME) IN ('status', 'tr_status', 'trans_status', 'transaction_status')
            ORDER BY CASE LOWER(COLUMN_NAME)
                WHEN 'status' THEN 1
                WHEN 'tr_status' THEN 2
                WHEN 'trans_status' THEN 3
                ELSE 4
            END;"

        Dim trStatusCol As String = Nothing
        Using cmdCol As New SqlCommand(colSql, sqlconn)
            Dim obj = cmdCol.ExecuteScalar()
            If obj IsNot Nothing AndAlso Not IsDBNull(obj) Then
                trStatusCol = obj.ToString().Trim()
            End If
        End Using

        For Each tr In trNumbers
            dismissedAssignUntil.Remove(tr)
            receiptEligibleTransactions.Remove(tr)
            knownQueueTransactions.Remove(tr)
            knownWaitingTransactions.Remove(tr)

            Using cmdDelStage As New SqlCommand("DELETE FROM Staged_Queue_Transactions WHERE TRNumber = @TRNumber;", sqlconn)
                cmdDelStage.Parameters.AddWithValue("@TRNumber", tr)
                cmdDelStage.ExecuteNonQuery()
            End Using

            If Not String.IsNullOrWhiteSpace(trStatusCol) Then
                Dim trSql As String = $"UPDATE Transaction_tbl SET [{trStatusCol}] = 'Cancelled' WHERE TransactionNumber = @TRNumber;"
                Using cmdTr As New SqlCommand(trSql, sqlconn)
                    cmdTr.Parameters.AddWithValue("@TRNumber", tr)
                    cmdTr.ExecuteNonQuery()
                End Using
            End If

            Dim commSql As String = "
                UPDATE Commission_tbl
                SET status = 'Cancelled'
                WHERE TransactionNumber = @TRNumber AND status = 'Pending';"

            Using cmdComm As New SqlCommand(commSql, sqlconn)
                cmdComm.Parameters.AddWithValue("@TRNumber", tr)
                cmdComm.ExecuteNonQuery()
            End Using
        Next

        updateslot(slotNumber)
    End Sub

    Private Sub CommitStagedTransactionToMainTables(ByVal trNumber As String, ByVal staffId As String)
        If String.IsNullOrWhiteSpace(trNumber) OrElse String.IsNullOrWhiteSpace(staffId) OrElse
           String.Equals(staffId.Trim(), "QUEUE", StringComparison.OrdinalIgnoreCase) Then
            Return
        End If

        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        Dim cid As String = ""
        Dim totalService As Integer = 0
        Dim totalAmount As Decimal = 0D
        Dim amountReceived As Decimal = 0D
        Dim changeAmount As Decimal = 0D
        Dim netAmount As Decimal = 0D
        Dim userStamp As String = ""
        Dim servicesRaw As String = ""
        Dim showReceiptOnSlot As Boolean = True
        Dim foundStaged As Boolean = False

        Dim loadStageSql As String = "
            SELECT TOP 1
                CID,
                TotalService,
                TotalAmount,
                AmountReceived,
                ChangeAmount,
                NetAmount,
                ISNULL(UserStamp, '') AS UserStamp,
                ISNULL(ServicesJson, '') AS ServicesJson,
                ISNULL(ShowReceiptOnSlot, 1) AS ShowReceiptOnSlot
            FROM Staged_Queue_Transactions
            WHERE TRNumber = @TRNumber;"

        Using cmdLoad As New SqlCommand(loadStageSql, sqlconn)
            cmdLoad.Parameters.AddWithValue("@TRNumber", trNumber)
            Using reader As SqlDataReader = cmdLoad.ExecuteReader()
                If reader.Read() Then
                    foundStaged = True
                    cid = reader("CID").ToString()
                    totalService = Convert.ToInt32(reader("TotalService"))
                    totalAmount = Convert.ToDecimal(reader("TotalAmount"))
                    amountReceived = Convert.ToDecimal(reader("AmountReceived"))
                    changeAmount = Convert.ToDecimal(reader("ChangeAmount"))
                    netAmount = Convert.ToDecimal(reader("NetAmount"))
                    userStamp = reader("UserStamp").ToString()
                    servicesRaw = reader("ServicesJson").ToString()
                    showReceiptOnSlot = Convert.ToBoolean(reader("ShowReceiptOnSlot"))
                End If
            End Using
        End Using

        If Not foundStaged Then Return

        If showReceiptOnSlot Then
            receiptEligibleTransactions.Add(trNumber.Trim())
        End If

        Dim insertTrSql As String = "
            IF NOT EXISTS (SELECT 1 FROM Transaction_tbl WHERE TransactionNumber = @TransactionNumber)
            BEGIN
                INSERT INTO Transaction_tbl
                    (TransactionNumber, CID, StaffId, TotalService, TotalAmount, AmountReceived, Change, NetAmount, TransactionDate, UserStamp)
                VALUES
                    (@TransactionNumber, @CID, @StaffId, @TotalService, @TotalAmount, @AmountReceived, @Change, @NetAmount, GETDATE(), @UserStamp);
            END
            ELSE
            BEGIN
                UPDATE Transaction_tbl
                SET StaffId = @StaffId
                WHERE TransactionNumber = @TransactionNumber
                  AND (StaffId = 'QUEUE' OR StaffId IS NULL OR StaffId = '');
            END;

            IF NOT EXISTS (SELECT 1 FROM Commission_tbl WHERE TransactionNumber = @TransactionNumber AND Staffid = @StaffId)
            BEGIN
                INSERT INTO Commission_tbl (TransactionNumber, ServiceDate, Staffid, commission, status)
                VALUES (@TransactionNumber, CAST(GETDATE() AS date), @StaffId,
                        CAST(@TotalAmount * 0.30 AS decimal(18,2)), 'Pending');
            END;"

        Using cmdTr As New SqlCommand(insertTrSql, sqlconn)
            cmdTr.Parameters.AddWithValue("@TransactionNumber", trNumber)
            cmdTr.Parameters.AddWithValue("@CID", cid)
            cmdTr.Parameters.AddWithValue("@StaffId", staffId)
            cmdTr.Parameters.AddWithValue("@TotalService", totalService)
            cmdTr.Parameters.AddWithValue("@TotalAmount", totalAmount)
            cmdTr.Parameters.AddWithValue("@AmountReceived", amountReceived)
            cmdTr.Parameters.AddWithValue("@Change", changeAmount)
            cmdTr.Parameters.AddWithValue("@NetAmount", netAmount)
            cmdTr.Parameters.AddWithValue("@UserStamp", userStamp)
            cmdTr.ExecuteNonQuery()
        End Using

        If Not String.IsNullOrWhiteSpace(servicesRaw) Then
            Dim delRecSql As String = "DELETE FROM Transaction_receipt WHERE TransactionNumber = @TransactionNumber;"
            Using cmdDelRec As New SqlCommand(delRecSql, sqlconn)
                cmdDelRec.Parameters.AddWithValue("@TransactionNumber", trNumber)
                cmdDelRec.ExecuteNonQuery()
            End Using

            For Each pair In servicesRaw.Split(";"c)
                If String.IsNullOrWhiteSpace(pair) Then Continue For
                Dim parts = pair.Split("|"c)
                If parts.Length >= 2 Then
                    Dim svcCode As String = parts(0).Trim()
                    Dim svcPrice As Decimal
                    If Decimal.TryParse(parts(1), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, svcPrice) AndAlso
                       Not String.IsNullOrWhiteSpace(svcCode) Then
                        Dim insRecSql As String = "INSERT INTO Transaction_receipt (TransactionNumber, SVC, Price) VALUES (@TransactionNumber, @SVC, @Price);"
                        Using cmdRec As New SqlCommand(insRecSql, sqlconn)
                            cmdRec.Parameters.AddWithValue("@TransactionNumber", trNumber)
                            cmdRec.Parameters.AddWithValue("@SVC", svcCode)
                            cmdRec.Parameters.AddWithValue("@Price", svcPrice)
                            cmdRec.ExecuteNonQuery()
                        End Using
                    End If
                End If
            Next
        End If

        Using cmdClean As New SqlCommand("DELETE FROM Staged_Queue_Transactions WHERE TRNumber = @TRNumber;", sqlconn)
            cmdClean.Parameters.AddWithValue("@TRNumber", trNumber)
            cmdClean.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub AssignStaffToSlotEntry(ByVal entry As QueueEntryInfo, ByVal staffId As String)
        EnsureConnectionOpen()

        If Not String.IsNullOrWhiteSpace(entry.TRNumber) Then
            receiptEligibleTransactions.Add(entry.TRNumber.Trim())
            knownWaitingTransactions.Remove(entry.TRNumber.Trim())
        End If

        Dim sql As String = "
            UPDATE Service_progress
            SET Staffid = @StaffId,
                Status = 'On Progress'
            WHERE TRNumber = @TRNumber
              AND VID = @VID
              AND Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmd.Parameters.AddWithValue("@VID", entry.VID)
            cmd.Parameters.AddWithValue("@StaffId", staffId)
            cmd.ExecuteNonQuery()
        End Using

        CommitStagedTransactionToMainTables(entry.TRNumber, staffId)
    End Sub

    Private Sub AssignStaffToQueuedEntryOnly(ByVal entry As QueueEntryInfo, ByVal staffId As String)
        EnsureConnectionOpen()

        If Not String.IsNullOrWhiteSpace(entry.TRNumber) Then
            receiptEligibleTransactions.Add(entry.TRNumber.Trim())
        End If

        ' Stays in Queue: keep out of Transaction_tbl until moved into a slot to start service
        Dim sql As String = "
            UPDATE Service_progress
            SET Staffid = @StaffId
            WHERE TRNumber = @TRNumber
              AND VID = @VID
              AND Status = 'On Queue';"

        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmd.Parameters.AddWithValue("@VID", entry.VID)
            cmd.Parameters.AddWithValue("@StaffId", staffId)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub NotifyWaitingForStaffInSlot(ByVal plateDisplay As String,
                                            ByVal trNumber As String,
                                            ByVal slotName As String)
        If Not hasLoadedSlotsOnce OrElse Not Me.IsHandleCreated OrElse Not Me.Visible OrElse isModalDialogOpen Then
            Return
        End If

        Dim cleanTr As String = If(trNumber, "").Trim()
        If Not String.IsNullOrWhiteSpace(cleanTr) Then
            If knownWaitingTransactions.Contains(cleanTr) Then Return
            knownWaitingTransactions.Add(cleanTr)
        End If

        Dim cleanPlate As String = If(String.IsNullOrWhiteSpace(plateDisplay), "Client", plateDisplay.Trim())
        Dim cleanSlot As String = If(slotName, "").Trim()

        isModalDialogOpen = True
        Try
            MessageBox.Show(
                Me,
                $"Vehicle [{cleanPlate}] (TR: {cleanTr}) has been placed in {cleanSlot} and is Waiting for Staff.",
                "Waiting for Staff",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
        Finally
            isModalDialogOpen = False
        End Try
    End Sub

    Public Sub ShowWaitingForStaffNoticeIfNeeded(ByVal trNumber As String,
                                                ByVal plateDisplay As String,
                                                ByVal slotName As String)
        If Not hasLoadedSlotsOnce Then
            hasLoadedSlotsOnce = True
        End If
        NotifyWaitingForStaffInSlot(plateDisplay, trNumber, slotName)
    End Sub

    Private Sub Dashboard_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        PictureBox2.Cursor = Cursors.Hand

        If Panel1.Width > 0 AndAlso Panel1.Height > 0 Then
            Dim rgn As IntPtr = CreateRoundRectRgn(0, 0, Panel1.Width, Panel1.Height, 30, 30)
            If Panel1.Region IsNot Nothing Then
                Panel1.Region.Dispose()
            End If
            Panel1.Region = Region.FromHrgn(rgn)
        End If

        currentBusinessDate = Date.Today
        Daymain.Text = currentBusinessDate.DayOfWeek.ToString()
        Dts.Text = currentBusinessDate.ToString("MM/dd/yy")
        Time.Text = Date.Now.ToString("HH:mm:ss")

        ResetSlotsForNewDay(onlyPreviousDays:=True)

        InitializeQueueUI()
        loadslots()
        InitializeStaffAvailableWatcher()
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Dim todayNow As Date = Date.Today
        Dts.Text = Date.Now.ToString("MM/dd/yy")
        Daymain.Text = todayNow.DayOfWeek.ToString()

        If todayNow > currentBusinessDate Then
            currentBusinessDate = todayNow
            dismissedAssignUntil.Clear()
            receiptEligibleTransactions.Clear()
            knownQueueTransactions.Clear()
            knownWaitingTransactions.Clear()
            ResetSlotsForNewDay(onlyPreviousDays:=False)
            loadslots()

            If Application.OpenForms().OfType(Of Transaction)().Any() Then
                Transaction.readslotavailable()
                Transaction.readavailablestaff()
                Transaction.readvehicle()
            End If
        End If
    End Sub

    Private Sub Timer2_Tick(sender As Object, e As EventArgs) Handles Timer2.Tick
        Time.Text = Date.Now.ToString("HH:mm:ss")
    End Sub

    Private Sub ResetSlotsForNewDay(ByVal onlyPreviousDays As Boolean)
        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        Dim resetSql As String
        If onlyPreviousDays Then
            resetSql = "
                DELETE SQ
                FROM Staged_Queue_Transactions AS SQ
                WHERE CAST(SQ.CreatedAt AS date) < CAST(GETDATE() AS date);

                DELETE SP
                FROM Service_progress AS SP
                LEFT JOIN Transaction_tbl AS T ON T.TransactionNumber = SP.TRNumber
                LEFT JOIN Staged_Queue_Transactions AS SQ ON SQ.TRNumber = SP.TRNumber
                WHERE COALESCE(CAST(T.TransactionDate AS date), CAST(SQ.CreatedAt AS date)) < CAST(GETDATE() AS date)
                  AND SP.Status IN ('On Progress', 'On going', 'On Queue', 'Waiting');

                UPDATE slot_tbl
                SET Status = 'Available'
                WHERE Slot NOT IN (
                    SELECT DISTINCT SlotNumber
                    FROM Service_progress
                    WHERE Status IN ('On Progress', 'On going', 'Waiting')
                      AND SlotNumber IS NOT NULL
                      AND SlotNumber <> 'Queue'
                );"
        Else
            resetSql = "
                DELETE FROM Staged_Queue_Transactions;

                DELETE FROM Service_progress
                WHERE Status IN ('On Progress', 'On going', 'On Queue', 'Waiting');

                UPDATE slot_tbl
                SET Status = 'Available';"
        End If

        Try
            Using cmdReset As New SqlCommand(resetSql, sqlconn)
                cmdReset.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            MessageBox.Show("Error resetting slots for the new day: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub ShowChildFormInPanel(childForm As Form, ParamArray formsToClose As Form())
        For Each frm As Form In formsToClose
            If frm IsNot Nothing AndAlso Not frm.IsDisposed Then
                frm.Close()
            End If
        Next

        childForm.TopLevel = False
        If Not Panel1.Controls.Contains(childForm) Then
            Panel1.Controls.Add(childForm)
        End If
        childForm.BringToFront()
        childForm.Show()
        Time.Show()
        Dts.Show()
    End Sub

    Private Function ShowLockedDialog(dlg As Form) As DialogResult
        If isModalDialogOpen OrElse dlg Is Nothing OrElse dlg.IsDisposed Then
            Return DialogResult.None
        End If

        isModalDialogOpen = True
        Dim prevTopMost As Boolean = dlg.TopMost
        Dim prevStartPos As FormStartPosition = dlg.StartPosition

        Try
            dlg.TopLevel = True
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.TopMost = True
            dlg.BringToFront()
            Return dlg.ShowDialog(Me)
        Finally
            dlg.TopMost = prevTopMost
            dlg.StartPosition = prevStartPos
            isModalDialogOpen = False
        End Try
    End Function

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        ShowChildFormInPanel(Staff_logs, Start, Staff_register, GenTransaction, GenEmReport, GenComReport, CommissionSumRep, Customer_Manager, ServiceManagement)
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        ShowChildFormInPanel(Customer_Manager, Payment, Start, GenEmReport, GenComReport, CommissionSumRep, Staff_logs, Staff_register, ServiceManagement)
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        ShowChildFormInPanel(ServiceManagement, Payment, GenTransaction, Start, GenComReport, CommissionSumRep, Staff_logs, Customer_Manager, Staff_register)
    End Sub

    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        ShowChildFormInPanel(GenComReport, Payment, GenTransaction, Staff_logs, Customer_Manager, Staff_register, GenEmReport, CommissionSumRep, ServiceManagement, Start)
    End Sub

    Private Sub Button7_Click(sender As Object, e As EventArgs) Handles Button7.Click
        ShowChildFormInPanel(Staff_register, Payment, GenTransaction, GenEmReport, GenComReport, CommissionSumRep, Staff_logs, Start, Customer_Manager)
    End Sub

    Private Sub PictureBox2_Click(sender As Object, e As EventArgs) Handles PictureBox2.Click
        If Staff_register IsNot Nothing AndAlso Not Staff_register.IsDisposed Then
            Staff_register.Hide()
        End If

        For Each frm As Form In {Payment, GenTransaction, GenEmReport, Staff_logs, Start, Customer_Manager, ServiceManagement, GenComReport, CommissionSumRep}
            If frm IsNot Nothing AndAlso Not frm.IsDisposed Then
                frm.Close()
            End If
        Next

        Time.Show()
        Dts.Show()
        loadslots()
        PositionQueuePanelBesideFlow()
    End Sub

    Private Sub Button6_Click(sender As Object, e As EventArgs) Handles Button6.Click
        Dim result As DialogResult = MessageBox.Show("Are you sure you want to logout?", "Logout", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If result = DialogResult.Yes Then
            Me.Hide()
            Login.Show()
            Login.Resetlogin()
            Application.Restart()
        End If
    End Sub

    Private Sub Button8_Click(sender As Object, e As EventArgs) Handles Button8.Click
        ShowLockedDialog(Scan)
    End Sub

    Private Sub FlowLayoutPanel1_Resize(sender As Object, e As EventArgs) Handles FlowLayoutPanel1.Resize
        LayoutSlotPanels()
        PositionQueuePanelBesideFlow()
    End Sub

    Private Sub LayoutSlotPanels()
        If FlowLayoutPanel1 Is Nothing OrElse FlowLayoutPanel1.Controls.Count = 0 Then Return

        FlowLayoutPanel1.SuspendLayout()
        Try
            FlowLayoutPanel1.AutoScroll = True

            Dim slotCount As Integer = Math.Max(1, FlowLayoutPanel1.Controls.Count)
            Dim usableHeight As Integer = Math.Max(240, FlowLayoutPanel1.ClientSize.Height - FlowLayoutPanel1.Padding.Vertical)
            Dim scrollbarAllowance As Integer = If(FlowLayoutPanel1.VerticalScroll.Visible, 20, 4)
            Dim availableWidth As Integer = FlowLayoutPanel1.ClientSize.Width - FlowLayoutPanel1.Padding.Horizontal - scrollbarAllowance

            For Each ctrl As Control In FlowLayoutPanel1.Controls
                Dim pnl As Panel = TryCast(ctrl, Panel)
                If pnl Is Nothing Then Continue For

                Dim targetWidth As Integer = Math.Max(140, availableWidth - pnl.Margin.Horizontal)
                Dim targetHeight As Integer = Math.Max(68, (usableHeight \ slotCount) - pnl.Margin.Vertical)
                pnl.Size = New Size(targetWidth, targetHeight)

                Dim innerWidth As Integer = pnl.ClientSize.Width - 24
                Dim btnHeight As Integer = Math.Max(22, Math.Min(28, pnl.ClientSize.Height \ 4))
                Dim actionBtnTop As Integer = Math.Max(26, Math.Min(30, pnl.ClientSize.Height - btnHeight - 30))

                For Each child As Control In pnl.Controls
                    If TypeOf child Is System.Windows.Forms.Button Then
                        If CStr(child.Tag) = "AssignStaffBtn" Then
                            child.Size = New Size(86, 22)
                            child.Location = New Point(Math.Max(12, pnl.ClientSize.Width - 184), actionBtnTop)
                            child.BringToFront()
                        ElseIf CStr(child.Tag) = "CancelSlotBtn" Then
                            child.Size = New Size(82, 22)
                            child.Location = New Point(Math.Max(12, pnl.ClientSize.Width - 94), actionBtnTop)
                            child.BringToFront()
                        ElseIf CStr(child.Tag) = "ShowReceiptBtn" Then
                            child.Size = New Size(94, 22)
                            child.Location = New Point(Math.Max(12, pnl.ClientSize.Width - 106), actionBtnTop)
                            child.BringToFront()
                        Else
                            child.Height = btnHeight
                            child.Width = Math.Max(80, innerWidth)
                            child.Location = New Point(12, pnl.ClientSize.Height - child.Height - 8)
                        End If
                    ElseIf TypeOf child Is Label Then
                        If CStr(child.Tag) = "StatusLabel" Then
                            child.Location = New Point(Math.Max(12, pnl.ClientSize.Width - child.Width - 12), 10)
                        ElseIf child.Top >= 32 AndAlso child.Top < pnl.ClientSize.Height - btnHeight - 12 Then
                            child.Top = Math.Max(28, (pnl.ClientSize.Height - btnHeight - 28) \ 2)
                        End If
                    End If
                Next
            Next
        Finally
            FlowLayoutPanel1.ResumeLayout(True)
        End Try
    End Sub

    Private Sub InitializeQueueUI()
        If queuePanel IsNot Nothing Then Return

        queuePanel = New Panel With {
            .BackColor = Color.FromArgb(240, 245, 250),
            .BorderStyle = BorderStyle.FixedSingle,
            .Width = 280
        }

        queueHeader = New Label With {
            .Text = "Queue (0)",
            .Font = New Font("Segoe UI", 11, FontStyle.Bold),
            .Location = New Point(12, 12),
            .AutoSize = True
        }

        flowQueueList = New FlowLayoutPanel With {
            .Location = New Point(12, 42),
            .Size = New Size(254, 320),
            .AutoScroll = True,
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False
        }

        queuePanel.Controls.Add(queueHeader)
        queuePanel.Controls.Add(flowQueueList)

        If FlowLayoutPanel1.Parent IsNot Nothing Then
            FlowLayoutPanel1.Parent.Controls.Add(queuePanel)
        Else
            Me.Controls.Add(queuePanel)
        End If

        PositionQueuePanelBesideFlow()
    End Sub

    Private Sub PositionQueuePanelBesideFlow()
        If queuePanel Is Nothing OrElse FlowLayoutPanel1 Is Nothing Then Return

        Dim gap As Integer = 12
        Dim minQueueWidth As Integer = 240
        Dim maxQueueWidth As Integer = Math.Max(240, Me.ClientSize.Width - FlowLayoutPanel1.Right - gap - 12)

        Dim parentWidth As Integer = If(FlowLayoutPanel1.Parent IsNot Nothing, FlowLayoutPanel1.Parent.ClientSize.Width, Me.ClientSize.Width)
        Dim remainingWidth As Integer = parentWidth - (FlowLayoutPanel1.Right + gap) - 12
        Dim desiredQueueWidth As Integer = Math.Max(minQueueWidth, Math.Min(maxQueueWidth, Math.Max(minQueueWidth, remainingWidth)))
        Dim fullHeight As Integer = Math.Max(200, FlowLayoutPanel1.Bottom - FlowLayoutPanel1.Top)

        queuePanel.Location = New Point(FlowLayoutPanel1.Right + gap, FlowLayoutPanel1.Top)
        queuePanel.Size = New Size(desiredQueueWidth, fullHeight)

        If flowQueueList IsNot Nothing Then
            flowQueueList.Location = New Point(12, 42)
            flowQueueList.Size = New Size(Math.Max(120, queuePanel.ClientSize.Width - 24), Math.Max(120, queuePanel.ClientSize.Height - 54))

            For Each itemCtrl As Control In flowQueueList.Controls
                itemCtrl.Width = Math.Max(100, flowQueueList.ClientSize.Width - 24)
            Next
        End If
    End Sub

    Private Sub LoadQueuedCustomers()
        If flowQueueList Is Nothing OrElse queueHeader Is Nothing Then Return
        EnsureConnectionOpen()
        flowQueueList.Controls.Clear()

        Dim qSql As String = "
            SELECT 
                SP.TRNumber,
                SP.VID,
                SP.Staffid,
                SP.SlotNumber,
                ISNULL(SP.Status, '') AS Status,
                ISNULL(D.plateNumber, '') AS PlateNumber,
                LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS StaffName
            FROM Service_progress AS SP
            LEFT JOIN vehicle_reg AS D ON D.rec = SP.VID
            LEFT JOIN Staff_Tbl AS C ON C.Staffid = SP.Staffid
            WHERE SP.Status = 'On Queue'
            ORDER BY SP.TRNumber ASC;"

        Dim queueCount As Integer = 0
        Dim activeQueueTRs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Dim newlyQueuedEntries As New List(Of QueueEntryInfo)()

        Using cmdQ As New SqlCommand(qSql, sqlconn)
            Using reader As SqlDataReader = cmdQ.ExecuteReader()
                While reader.Read()
                    queueCount += 1
                    Dim entry As New QueueEntryInfo With {
                        .TRNumber = reader("TRNumber").ToString().Trim(),
                        .VID = reader("VID").ToString().Trim(),
                        .StaffId = reader("Staffid").ToString().Trim(),
                        .SlotNumber = reader("SlotNumber").ToString().Trim(),
                        .Status = reader("Status").ToString().Trim(),
                        .PlateNumber = reader("PlateNumber").ToString().Trim(),
                        .StaffName = reader("StaffName").ToString().Trim()
                    }

                    If Not String.IsNullOrWhiteSpace(entry.TRNumber) Then
                        activeQueueTRs.Add(entry.TRNumber)
                        If Not knownQueueTransactions.Contains(entry.TRNumber) Then
                            knownQueueTransactions.Add(entry.TRNumber)
                            newlyQueuedEntries.Add(entry)
                        End If
                    End If

                    Dim cardWidth As Integer = Math.Max(120, flowQueueList.ClientSize.Width - 24)
                    Dim card As New Panel With {
                        .Width = cardWidth,
                        .Height = 88,
                        .BackColor = Color.White,
                        .BorderStyle = BorderStyle.FixedSingle,
                        .Margin = New Padding(0, 0, 0, 6)
                    }

                    Dim lblTitle As New Label With {
                        .Text = $"#{queueCount} - {If(String.IsNullOrWhiteSpace(entry.PlateNumber), "VID " & entry.VID, entry.PlateNumber)}",
                        .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
                        .Location = New Point(8, 6),
                        .AutoSize = True
                    }

                    Dim lblSub As New Label With {
                        .Text = $"Staff: {If(String.IsNullOrWhiteSpace(entry.StaffName) OrElse String.Equals(entry.StaffId, "QUEUE", StringComparison.OrdinalIgnoreCase), "Unassigned", entry.StaffName)} ({entry.TRNumber})",
                        .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
                        .ForeColor = Color.DimGray,
                        .Location = New Point(8, 26),
                        .AutoSize = True
                    }

                    Dim btnToSlot As New System.Windows.Forms.Button With {
                        .Text = "Move to Slot",
                        .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
                        .Size = New Size(96, 26),
                        .Location = New Point(8, 52),
                        .BackColor = Color.FromArgb(185, 211, 238),
                        .Tag = entry
                    }
                    AddHandler btnToSlot.Click, AddressOf QueueMoveToSlot_Click

                    Dim btnEditQueue As New System.Windows.Forms.Button With {
                        .Text = "Cancel Queue",
                        .Font = New Font("Segoe UI", 8.5F, FontStyle.Regular),
                        .Size = New Size(104, 26),
                        .Location = New Point(110, 52),
                        .BackColor = Color.Gainsboro,
                        .Tag = entry
                    }
                    AddHandler btnEditQueue.Click, AddressOf QueueEditDelete_Click

                    card.Controls.Add(lblTitle)
                    card.Controls.Add(lblSub)
                    card.Controls.Add(btnToSlot)
                    card.Controls.Add(btnEditQueue)
                    flowQueueList.Controls.Add(card)
                End While
            End Using
        End Using

        ' Prune transactions that left the queue so re-queueing can notify if needed
        knownQueueTransactions.IntersectWith(activeQueueTRs)

        queueHeader.Text = $"Queue ({queueCount})"
        If allSlotsFull Then
            queueHeader.ForeColor = Color.DarkRed
            queuePanel.BackColor = Color.FromArgb(255, 244, 229)
        Else
            queueHeader.ForeColor = Color.Black
            queuePanel.BackColor = Color.FromArgb(240, 245, 250)
        End If

        If hasLoadedSlotsOnce Then
            For Each newEntry In newlyQueuedEntries
                Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(newEntry.PlateNumber), "VID " & newEntry.VID, newEntry.PlateNumber)
                MessageBox.Show(
                    $"Vehicle [{plateDisplay}] (TR: {newEntry.TRNumber}) has been added to the Queue.",
                    "Added to Queue",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information)
            Next
        End If
    End Sub

    Private Function ShowConfirmSlotDialog(ByVal plateDisplay As String,
                                           ByVal trNumber As String,
                                           ByVal targetSlot As String) As Boolean
        Using confirmDlg As New Form()
            confirmDlg.Text = "Confirm Slot Assignment"
            confirmDlg.Size = New Size(350, 175)
            confirmDlg.StartPosition = FormStartPosition.CenterParent
            confirmDlg.FormBorderStyle = FormBorderStyle.FixedDialog
            confirmDlg.MaximizeBox = False
            confirmDlg.MinimizeBox = False

            Dim lblMessage As New Label With {
                .Text = $"Put vehicle [{plateDisplay}] (TR: {trNumber}) into {targetSlot}?",
                .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
                .Location = New Point(16, 18),
                .Size = New Size(310, 46)
            }

            Dim btnConfirm As New System.Windows.Forms.Button With {
                .Text = "Confirm",
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                .Location = New Point(134, 88),
                .Size = New Size(96, 32),
                .BackColor = Color.FromArgb(185, 211, 238),
                .DialogResult = DialogResult.OK
            }

            Dim btnCancel As New System.Windows.Forms.Button With {
                .Text = "Cancel",
                .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                .Location = New Point(236, 88),
                .Size = New Size(86, 32),
                .DialogResult = DialogResult.Cancel
            }

            confirmDlg.Controls.Add(lblMessage)
            confirmDlg.Controls.Add(btnConfirm)
            confirmDlg.Controls.Add(btnCancel)
            confirmDlg.AcceptButton = btnConfirm
            confirmDlg.CancelButton = btnCancel

            Return (confirmDlg.ShowDialog(Me) = DialogResult.OK)
        End Using
    End Function

    Private Function GetFirstAvailableSlot() As String
        EnsureConnectionOpen()
        Dim sql As String = "SELECT TOP 1 Slot FROM slot_tbl WHERE Status = 'Available' ORDER BY Slot ASC"
        Using cmd As New SqlCommand(sql, sqlconn)
            Dim obj = cmd.ExecuteScalar()
            If obj Is Nothing OrElse IsDBNull(obj) Then Return ""
            Return obj.ToString().Trim()
        End Using
    End Function

    Private Function PromptStaffForSlot(ByVal plateDisplay As String,
                                       ByVal trNumber As String,
                                       ByVal targetSlot As String,
                                       Optional ByVal defaultStaffId As String = "") As String
        EnsureConnectionOpen()

        Dim availStaff As New List(Of StaffChoiceItem)()
        Dim staffSql As String = "
            WITH LatestLogs AS (
                SELECT E.staff_id, E.T_stat,
                       ROW_NUMBER() OVER (PARTITION BY E.staff_id ORDER BY E.Timelog DESC, E.Rec DESC) AS rn
                FROM Emp_logs AS E
                WHERE E.T_date = CAST(GETDATE() AS date)
            )
            SELECT S.Staffid, S.Fname, S.Lname, S.Extension
            FROM LatestLogs AS LL
            INNER JOIN Staff_Tbl AS S ON S.Staffid = LL.staff_id
            WHERE LL.rn = 1
              AND LL.T_stat = 'IN'
              AND LOWER(LTRIM(RTRIM(ISNULL(S.Status, '')))) NOT IN ('resigned', 'resign')
              AND NOT EXISTS (
                  SELECT 1
                  FROM Service_progress AS SP
                  WHERE SP.Staffid = S.Staffid
                    AND SP.Status IN ('On Progress', 'On going', 'On Queue', 'Waiting')
              )
            ORDER BY S.Fname, S.Lname;"

        Using cmd As New SqlCommand(staffSql, sqlconn)
            Using reader As SqlDataReader = cmd.ExecuteReader()
                While reader.Read()
                    Dim sid As String = reader("Staffid").ToString().Trim()
                    Dim fullName As String = String.Join(" ", {
                        reader("Fname").ToString().Trim(),
                        reader("Lname").ToString().Trim(),
                        reader("Extension").ToString().Trim()
                    }.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))

                    availStaff.Add(New StaffChoiceItem With {
                        .StaffId = sid,
                        .DisplayText = $"{sid} - {fullName}"
                    })
                End While
            End Using
        End Using

        If availStaff.Count = 0 Then
            Return Nothing
        End If

        isModalDialogOpen = True
        Try
            Using dlg As New Form()
                dlg.Text = "Assign Staff Before Slot"
                dlg.Size = New Size(380, 215)
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False

                Dim lblInfo As New Label With {
                    .Text = $"Vehicle [{plateDisplay}] (TR: {trNumber}) -> {targetSlot}",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                    .Location = New Point(16, 14),
                    .Size = New Size(340, 22)
                }

                Dim lblPrompt As New Label With {
                    .Text = "Who will be the staff assigned to this slot?",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(16, 38),
                    .Size = New Size(340, 22)
                }

                Dim cmbStaff As New ComboBox With {
                    .DropDownStyle = ComboBoxStyle.DropDownList,
                    .Font = New Font("Segoe UI", 9.5F, FontStyle.Regular),
                    .Location = New Point(16, 66),
                    .Size = New Size(336, 28)
                }

                For Each item In availStaff
                    cmbStaff.Items.Add(item)
                Next

                Dim matched = availStaff.FirstOrDefault(
                    Function(x) String.Equals(x.StaffId, defaultStaffId, StringComparison.OrdinalIgnoreCase))
                If matched IsNot Nothing Then
                    cmbStaff.SelectedItem = matched
                Else
                    cmbStaff.SelectedIndex = 0
                End If

                Dim btnConfirm As New System.Windows.Forms.Button With {
                    .Text = "Assign & Move",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
                    .Location = New Point(144, 122),
                    .Size = New Size(112, 32),
                    .BackColor = Color.FromArgb(185, 211, 238),
                    .DialogResult = DialogResult.OK
                }

                Dim btnCancel As New System.Windows.Forms.Button With {
                    .Text = "Cancel",
                    .Font = New Font("Segoe UI", 9.0F, FontStyle.Regular),
                    .Location = New Point(264, 122),
                    .Size = New Size(88, 32),
                    .DialogResult = DialogResult.Cancel
                }

                dlg.Controls.Add(lblInfo)
                dlg.Controls.Add(lblPrompt)
                dlg.Controls.Add(cmbStaff)
                dlg.Controls.Add(btnConfirm)
                dlg.Controls.Add(btnCancel)
                dlg.AcceptButton = btnConfirm
                dlg.CancelButton = btnCancel

                If dlg.ShowDialog(Me) <> DialogResult.OK OrElse cmbStaff.SelectedItem Is Nothing Then
                    Return Nothing
                End If

                Return DirectCast(cmbStaff.SelectedItem, StaffChoiceItem).StaffId
            End Using
        Finally
            isModalDialogOpen = False
        End Try
    End Function

    Private Sub QueueMoveToSlot_Click(sender As Object, e As EventArgs)
        Dim btn As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim entry As QueueEntryInfo = DirectCast(btn.Tag, QueueEntryInfo)

        Dim availableSlots As List(Of String) = GetAvailableSlotNames()
        If availableSlots.Count = 0 Then
            MessageBox.Show("No available slots right now. Complete an active slot job first.", "All Slots Full", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(entry.PlateNumber), "VID " & entry.VID, entry.PlateNumber)
        Dim targetSlot As String = PromptAvailableSlotForQueue(plateDisplay, entry.TRNumber, availableSlots)
        If String.IsNullOrWhiteSpace(targetSlot) Then Return

        If IsQueueEntryUnassigned(entry) Then
            Dim chosenStaffId As String = PromptStaffForSlot(plateDisplay, entry.TRNumber, targetSlot)
            If Not String.IsNullOrWhiteSpace(chosenStaffId) Then
                entry.StaffId = chosenStaffId
            Else
                entry.StaffId = "QUEUE"
            End If
        Else
            If Not ShowConfirmSlotDialog(plateDisplay, entry.TRNumber, targetSlot) Then Return
        End If

        Try
            AssignSpecificQueueEntryToSlot(entry, targetSlot)
            loadslots()

            If Application.OpenForms().OfType(Of Transaction)().Any() Then
                Transaction.readavailablestaff()
                Transaction.readslotavailable()
                Transaction.readvehicle()
            End If

            MessageBox.Show($"{plateDisplay} has been moved to {targetSlot}.", "Assigned to Slot", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show("Error moving queued customer to slot: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub AssignSpecificQueueEntryToSlot(ByVal entry As QueueEntryInfo, ByVal slotNumber As String)
        EnsureConnectionOpen()

        If Not String.IsNullOrWhiteSpace(entry.TRNumber) Then
            dismissedAssignUntil.Remove(entry.TRNumber)
            receiptEligibleTransactions.Add(entry.TRNumber.Trim())
            knownQueueTransactions.Remove(entry.TRNumber.Trim())
        End If

        Dim cleanStaffId As String = If(entry.StaffId, "").Trim()
        Dim hasValidStaff As Boolean = Not String.IsNullOrWhiteSpace(cleanStaffId) AndAlso
                                       Not String.Equals(cleanStaffId, "QUEUE", StringComparison.OrdinalIgnoreCase)

        Dim sql As String = "
            UPDATE Service_progress
            SET Staffid = CASE WHEN @HasValidStaff = 1 THEN @StaffId ELSE 'QUEUE' END,
                SlotNumber = @SlotNumber,
                Status = CASE WHEN @HasValidStaff = 1 THEN 'On Progress' ELSE 'Waiting' END
            WHERE TRNumber = @TRNumber
              AND VID = @VID
              AND Status IN ('On Progress', 'On going', 'On Queue', 'Waiting');

            UPDATE slot_tbl
            SET Status = 'Occupied'
            WHERE Slot = @SlotNumber;"

        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.Parameters.AddWithValue("@SlotNumber", slotNumber)
            cmd.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmd.Parameters.AddWithValue("@VID", entry.VID)
            cmd.Parameters.AddWithValue("@StaffId", cleanStaffId)
            cmd.Parameters.AddWithValue("@HasValidStaff", If(hasValidStaff, 1, 0))
            cmd.ExecuteNonQuery()
        End Using

        If hasValidStaff Then
            CommitStagedTransactionToMainTables(entry.TRNumber, cleanStaffId)
        Else
            Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(entry.PlateNumber), "VID " & entry.VID, entry.PlateNumber)
            NotifyWaitingForStaffInSlot(plateDisplay, entry.TRNumber, slotNumber)
        End If
    End Sub

    Private Sub QueueEditDelete_Click(sender As Object, e As EventArgs)
        Dim btn As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim entry As QueueEntryInfo = DirectCast(btn.Tag, QueueEntryInfo)

        Using dlg As New Form()
            dlg.Text = "Cancel Queue Item"
            dlg.Size = New Size(340, 200)
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog
            dlg.MaximizeBox = False
            dlg.MinimizeBox = False

            Dim lblInfo As New Label With {
                .Text = $"Vehicle: {If(String.IsNullOrWhiteSpace(entry.PlateNumber), "VID " & entry.VID, entry.PlateNumber)}  |  TR: {entry.TRNumber}",
                .Font = New Font("Segoe UI", 9, FontStyle.Bold),
                .Location = New Point(14, 14),
                .AutoSize = True
            }

            Dim lblStaff As New Label With {
                .Text = "Staff ID:",
                .Font = New Font("Segoe UI", 9),
                .Location = New Point(14, 46),
                .AutoSize = True
            }

            Dim txtStaff As New TextBox With {
                .Text = entry.StaffId,
                .Font = New Font("Segoe UI", 9),
                .Location = New Point(80, 43),
                .Size = New Size(230, 24),
                .ReadOnly = True,
                .Enabled = False
            }

            Dim btnCancelQueue As New System.Windows.Forms.Button With {
                .Text = "Cancel Queue",
                .Location = New Point(112, 96),
                .Size = New Size(110, 32),
                .BackColor = Color.LightCoral
            }

            Dim btnCancel As New System.Windows.Forms.Button With {
                .Text = "Cancel",
                .Location = New Point(230, 96),
                .Size = New Size(80, 32),
                .DialogResult = DialogResult.Cancel
            }

            AddHandler btnCancelQueue.Click, Sub()
                                                 Dim delConfirm = MessageBox.Show("Cancel this queue item and update its status to Cancelled?", "Confirm Cancel Queue", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                                                 If delConfirm = DialogResult.Yes Then
                                                     Try
                                                         DeleteQueuedEntry(entry)
                                                         dlg.DialogResult = DialogResult.OK
                                                         dlg.Close()
                                                     Catch ex As Exception
                                                         MessageBox.Show("Error cancelling queue item: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                                                     End Try
                                                 End If
                                             End Sub

            dlg.Controls.Add(lblInfo)
            dlg.Controls.Add(lblStaff)
            dlg.Controls.Add(txtStaff)
            dlg.Controls.Add(btnCancelQueue)
            dlg.Controls.Add(btnCancel)
            dlg.CancelButton = btnCancel

            If dlg.ShowDialog(Me) = DialogResult.OK Then
                loadslots()
                If Application.OpenForms().OfType(Of Transaction)().Any() Then
                    Transaction.readavailablestaff()
                    Transaction.readvehicle()
                End If
            End If
        End Using
    End Sub

    Private Sub DeleteQueuedEntry(ByVal entry As QueueEntryInfo)
        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        If Not String.IsNullOrWhiteSpace(entry.TRNumber) Then
            dismissedAssignUntil.Remove(entry.TRNumber)
            receiptEligibleTransactions.Remove(entry.TRNumber)
            knownQueueTransactions.Remove(entry.TRNumber)
        End If

        Dim spSql As String = "
            UPDATE Service_progress
            SET Status = 'Cancelled'
            WHERE TRNumber = @TRNumber
              AND VID = @VID
              AND Status = 'On Queue';"

        Using cmdSp As New SqlCommand(spSql, sqlconn)
            cmdSp.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmdSp.Parameters.AddWithValue("@VID", entry.VID)
            cmdSp.ExecuteNonQuery()
        End Using

        Using cmdDelStage As New SqlCommand("DELETE FROM Staged_Queue_Transactions WHERE TRNumber = @TRNumber;", sqlconn)
            cmdDelStage.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmdDelStage.ExecuteNonQuery()
        End Using

        Dim colSql As String = "
            SELECT TOP 1 COLUMN_NAME
            FROM INFORMATION_SCHEMA.COLUMNS
            WHERE TABLE_NAME = 'Transaction_tbl'
              AND LOWER(COLUMN_NAME) IN ('status', 'tr_status', 'trans_status', 'transaction_status')
            ORDER BY CASE LOWER(COLUMN_NAME)
                WHEN 'status' THEN 1
                WHEN 'tr_status' THEN 2
                WHEN 'trans_status' THEN 3
                ELSE 4
            END;"

        Dim trStatusCol As String = Nothing
        Using cmdCol As New SqlCommand(colSql, sqlconn)
            Dim obj = cmdCol.ExecuteScalar()
            If obj IsNot Nothing AndAlso Not IsDBNull(obj) Then
                trStatusCol = obj.ToString().Trim()
            End If
        End Using

        If Not String.IsNullOrWhiteSpace(trStatusCol) Then
            Dim trSql As String = $"UPDATE Transaction_tbl SET [{trStatusCol}] = 'Cancelled' WHERE TransactionNumber = @TRNumber;"
            Using cmdTr As New SqlCommand(trSql, sqlconn)
                cmdTr.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
                cmdTr.ExecuteNonQuery()
            End Using
        End If

        Dim commSql As String = "
            UPDATE Commission_tbl
            SET status = 'Cancelled'
            WHERE TransactionNumber = @TRNumber AND status = 'Pending';"

        Using cmdComm As New SqlCommand(commSql, sqlconn)
            cmdComm.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmdComm.ExecuteNonQuery()
        End Using

        If Not String.IsNullOrWhiteSpace(entry.StaffId) AndAlso Not String.Equals(entry.StaffId, "QUEUE", StringComparison.OrdinalIgnoreCase) Then
            Dim logSql As String = "
                UPDATE E
                SET T_stat = 'IN'
                FROM Emp_logs AS E
                WHERE E.staff_id = @StaffId
                  AND E.T_date = CAST(GETDATE() AS date)
                  AND E.T_stat <> 'OUT'
                  AND E.Rec = (
                      SELECT TOP 1 Rec
                      FROM Emp_logs
                      WHERE staff_id = @StaffId AND T_date = CAST(GETDATE() AS date)
                      ORDER BY Rec DESC
                  );"

            Using cmdLog As New SqlCommand(logSql, sqlconn)
                cmdLog.Parameters.AddWithValue("@StaffId", entry.StaffId)
                cmdLog.ExecuteNonQuery()
            End Using
        End If
    End Sub



    Public Sub MarkWaitingTransactionAsNotified(ByVal trNumber As String)
        If Not String.IsNullOrWhiteSpace(trNumber) Then
            knownWaitingTransactions.Add(trNumber.Trim())
        End If
    End Sub
    Sub loadslots()
        If sqlconn Is Nothing OrElse String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Connect()
        End If

        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        Dim slotQuery As String = "
        SELECT
            A.Slot,
            COALESCE(B.Status, A.Status) AS SlotStatus,
            LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS Staff,
            ISNULL(D.plateNumber, '') AS PlateNumber,
            ISNULL(B.TRNumber, '') AS TRNumber,
            CASE WHEN SQ.TRNumber IS NOT NULL THEN 1 ELSE 0 END AS HasStagedRow
        FROM slot_tbl AS A WITH (NOLOCK)
        OUTER APPLY (
            SELECT TOP 1 SP.Status, SP.Staffid, SP.VID, SP.TRNumber
            FROM Service_progress AS SP WITH (NOLOCK)
            WHERE SP.SlotNumber = A.Slot
              AND SP.Status IN ('On Progress', 'On going', 'Waiting')
            ORDER BY (SELECT NULL)
        ) AS B
        LEFT JOIN Staff_Tbl AS C WITH (NOLOCK)
            ON C.Staffid = B.Staffid
        LEFT JOIN vehicle_reg AS D WITH (NOLOCK)
            ON D.rec = B.VID
        LEFT JOIN Staged_Queue_Transactions AS SQ WITH (NOLOCK)
            ON SQ.TRNumber = B.TRNumber
        ORDER BY A.Slot ASC;"

        Try
            Dim rows As New List(Of Tuple(Of String, String, String, String, String, Boolean))()

            Using localConn As New SqlConnection(sqlconn.ConnectionString)
                Using cmdLoad As New SqlCommand(slotQuery, localConn)
                    cmdLoad.CommandTimeout = 60
                    localConn.Open()

                    Using reader As SqlDataReader = cmdLoad.ExecuteReader()
                        While reader.Read()
                            rows.Add(Tuple.Create(
                                reader("Slot").ToString().Trim(),
                                reader("SlotStatus").ToString().Trim(),
                                reader("Staff").ToString().Trim(),
                                reader("PlateNumber").ToString().Trim(),
                                reader("TRNumber").ToString().Trim(),
                                Convert.ToBoolean(reader("HasStagedRow"))
                            ))
                        End While
                    End Using
                End Using
            End Using

            FlowLayoutPanel1.SuspendLayout()
            FlowLayoutPanel1.Controls.Clear()

            Dim totalSlots As Integer = 0
            Dim availableSlots As Integer = 0
            Dim activeWaitingTRs As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim newlyWaitingEntries As New List(Of Tuple(Of String, String, String))()

            For Each row In rows
                Dim slotRaw As String = row.Item1
                Dim slotNum As String = slotRaw.Replace("Slot", "").Trim()
                Dim rawStatus As String = row.Item2
                Dim staff As String = row.Item3
                Dim plate As String = row.Item4
                Dim trNumber As String = row.Item5
                Dim hasStagedRow As Boolean = row.Item6

                If Not String.IsNullOrWhiteSpace(trNumber) AndAlso hasStagedRow Then
                    receiptEligibleTransactions.Add(trNumber)
                End If

                Dim isAvailable As Boolean = String.Equals(rawStatus, "Available", StringComparison.OrdinalIgnoreCase)
                Dim isJobInProgress As Boolean = Not isAvailable
                Dim isWaitingForStaff As Boolean = isJobInProgress AndAlso
                    (String.IsNullOrWhiteSpace(staff) OrElse String.Equals(rawStatus, "Waiting", StringComparison.OrdinalIgnoreCase))

                If isWaitingForStaff AndAlso Not String.IsNullOrWhiteSpace(trNumber) Then
                    receiptEligibleTransactions.Add(trNumber)
                    activeWaitingTRs.Add(trNumber)
                    If Not knownWaitingTransactions.Contains(trNumber) Then
                        knownWaitingTransactions.Add(trNumber)
                        newlyWaitingEntries.Add(Tuple.Create(plate, trNumber, "Slot " & slotNum))
                    End If
                End If

                Dim displayStatus As String = If(isAvailable, "Available", If(isWaitingForStaff, "Waiting", "On Progress"))
                Dim statusColor As Color = If(isAvailable, Color.Black, If(isWaitingForStaff, Color.DarkGoldenrod, Color.Green))

                Dim canShowReceiptOnSlot As Boolean = isJobInProgress AndAlso
                                                      Not isWaitingForStaff AndAlso
                                                      Not String.IsNullOrWhiteSpace(trNumber) AndAlso
                                                      receiptEligibleTransactions.Contains(trNumber)

                totalSlots += 1
                If isAvailable Then
                    availableSlots += 1
                End If

                Dim pnl As New Panel With {
                    .Size = New Size(220, 110),
                    .BackColor = Color.FromArgb(185, 211, 238),
                    .BorderStyle = BorderStyle.FixedSingle,
                    .Margin = New Padding(4)
                }

                Dim lblPlate As New Label With {
                    .Text = If(isAvailable, "Plate Number", plate),
                    .Font = New Font("Segoe UI", 10, FontStyle.Bold),
                    .Location = New Point(12, 8),
                    .AutoSize = True
                }

                Dim lblStatus As New Label With {
                    .Text = displayStatus,
                    .Font = New Font("Segoe UI", 9, FontStyle.Bold),
                    .ForeColor = statusColor,
                    .Location = New Point(135, 10),
                    .AutoSize = True,
                    .Tag = "StatusLabel"
                }

                Dim lblStaff As New Label With {
                    .Text = If(isAvailable, "Staff Name", If(isWaitingForStaff, "Waiting for Staff", staff)),
                    .Font = New Font("Segoe UI", 9, FontStyle.Regular),
                    .Location = New Point(12, 30),
                    .AutoSize = True
                }

                Dim btnSlot As New System.Windows.Forms.Button With {
                    .Text = "Slot " & slotNum,
                    .Size = New Size(194, 24),
                    .Location = New Point(12, 54),
                    .BackColor = If(isJobInProgress, Color.White, Color.LightGray),
                    .FlatStyle = FlatStyle.Standard,
                    .Enabled = isJobInProgress,
                    .Tag = slotNum
                }
                AddHandler btnSlot.Click, AddressOf SlotButton_Click

                pnl.Controls.Add(lblPlate)
                pnl.Controls.Add(lblStatus)
                pnl.Controls.Add(lblStaff)

                If isWaitingForStaff Then
                    Dim btnAssignStaff As New System.Windows.Forms.Button With {
                        .Text = "Assign Staff",
                        .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
                        .Size = New Size(86, 22),
                        .Location = New Point(12, 28),
                        .BackColor = Color.FromArgb(255, 236, 179),
                        .Tag = "AssignStaffBtn"
                    }
                    btnAssignStaff.AccessibleDescription = "Slot " & slotNum
                    AddHandler btnAssignStaff.Click, AddressOf SlotAssignStaffButton_Click
                    pnl.Controls.Add(btnAssignStaff)
                    btnAssignStaff.BringToFront()

                    Dim btnCancelSlot As New System.Windows.Forms.Button With {
                        .Text = "Cancel",
                        .Font = New Font("Segoe UI", 8.0F, FontStyle.Regular),
                        .Size = New Size(82, 22),
                        .Location = New Point(104, 28),
                        .BackColor = Color.LightCoral,
                        .Tag = "CancelSlotBtn"
                    }
                    btnCancelSlot.AccessibleDescription = "Slot " & slotNum
                    AddHandler btnCancelSlot.Click, AddressOf SlotCancelWaitingButton_Click
                    pnl.Controls.Add(btnCancelSlot)
                    btnCancelSlot.BringToFront()
                ElseIf canShowReceiptOnSlot Then
                    Dim btnShowReceipt As New System.Windows.Forms.Button With {
                        .Text = "Show receipt",
                        .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
                        .Size = New Size(94, 22),
                        .Location = New Point(112, 28),
                        .BackColor = Color.FromArgb(212, 237, 218),
                        .Tag = "ShowReceiptBtn"
                    }
                    btnShowReceipt.AccessibleDescription = trNumber
                    AddHandler btnShowReceipt.Click, AddressOf SlotShowReceiptButton_Click
                    pnl.Controls.Add(btnShowReceipt)
                    btnShowReceipt.BringToFront()
                End If

                pnl.Controls.Add(btnSlot)

                FlowLayoutPanel1.Controls.Add(pnl)
            Next

            FlowLayoutPanel1.ResumeLayout(True)

            allSlotsFull = (totalSlots > 0 AndAlso availableSlots = 0)
            LayoutSlotPanels()
            LoadQueuedCustomers()
            PositionQueuePanelBesideFlow()
            knownWaitingTransactions.IntersectWith(activeWaitingTRs)

            If hasLoadedSlotsOnce AndAlso Me.Visible AndAlso Not isModalDialogOpen Then
                For Each waitItem In newlyWaitingEntries
                    Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(waitItem.Item1), "Client", waitItem.Item1)
                    NotifyWaitingForStaffInSlot(plateDisplay, waitItem.Item2, waitItem.Item3)
                Next
            End If

            hasLoadedSlotsOnce = True
        Catch ex As Exception
            If FlowLayoutPanel1 IsNot Nothing Then
                FlowLayoutPanel1.ResumeLayout(True)
            End If
            MessageBox.Show("Error loading slots: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Function GetActiveSlotTRNumber(ByVal slotNumber As String) As String
        EnsureConnectionOpen()
        Dim sql As String = "
            SELECT TOP 1 ISNULL(TRNumber, '')
            FROM Service_progress
            WHERE SlotNumber = @SlotNumber
              AND Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.Parameters.AddWithValue("@SlotNumber", slotNumber)
            Dim obj = cmd.ExecuteScalar()
            If obj Is Nothing OrElse IsDBNull(obj) Then Return ""
            Return obj.ToString().Trim()
        End Using
    End Function

    Private Sub SlotButton_Click(sender As Object, e As EventArgs)
        Dim clickedButton As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim selectedSlot As String = "Slot " & clickedButton.Tag.ToString().Trim()

        Dim confirm = MessageBox.Show("Do you want make this job progress complete?", "Confirm Completion", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If confirm = DialogResult.Yes Then
            Try
                Dim completedTrNumber As String = GetActiveSlotTRNumber(selectedSlot)
                If Not String.IsNullOrWhiteSpace(completedTrNumber) Then
                    receiptEligibleTransactions.Remove(completedTrNumber)
                End If

                restorestafflog(selectedSlot)
                deleteonprogress(selectedSlot)
                updateslot(selectedSlot)

                ' Priority by earliest TRNumber made (whether Waiting for Staff or On Queue)
                Dim nextEntry As QueueEntryInfo = GetNextPriorityEntry()
                If nextEntry IsNot Nothing Then
                    Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(nextEntry.PlateNumber), "VID " & nextEntry.VID, nextEntry.PlateNumber)
                    Dim existingSlot As String = If(nextEntry.SlotNumber, "").Trim()
                    Dim isWaitingInOwnSlot As Boolean = Not String.IsNullOrWhiteSpace(existingSlot) AndAlso
                        Not String.Equals(existingSlot, "Queue", StringComparison.OrdinalIgnoreCase)

                    If isWaitingInOwnSlot Then
                        ' Keep its existing slot; only ask which available staff to assign
                        Dim chosenStaffId As String = PromptStaffForSlot(plateDisplay, nextEntry.TRNumber, existingSlot)
                        If Not String.IsNullOrWhiteSpace(chosenStaffId) Then
                            AssignStaffToSlotEntry(nextEntry, chosenStaffId)
                        End If
                    Else
                        ' Entry is from Queue: assign into the newly completed slot
                        If IsQueueEntryUnassigned(nextEntry) Then
                            Dim chosenStaffId As String = PromptStaffForSlot(plateDisplay, nextEntry.TRNumber, selectedSlot)
                            If Not String.IsNullOrWhiteSpace(chosenStaffId) Then
                                nextEntry.StaffId = chosenStaffId
                            Else
                                nextEntry.StaffId = "QUEUE"
                            End If
                            AssignSpecificQueueEntryToSlot(nextEntry, selectedSlot)
                        Else
                            If ShowConfirmSlotDialog(plateDisplay, nextEntry.TRNumber, selectedSlot) Then
                                AssignSpecificQueueEntryToSlot(nextEntry, selectedSlot)
                            End If
                        End If
                    End If
                End If

                loadslots()

                If Application.OpenForms().OfType(Of Transaction)().Any() Then
                    Transaction.readavailablestaff()
                    Transaction.readslotavailable()
                    Transaction.readvehicle()
                End If

                MessageBox.Show("Slots Have been update", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show("Error completing slot job: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If
    End Sub

    Private Function GetNextPriorityEntry() As QueueEntryInfo
        EnsureConnectionOpen()

        ' Priority by earliest TRNumber made whether in Queue or Waiting for Staff
        Dim sql As String = "
            SELECT TOP 1
                SP.TRNumber,
                SP.VID,
                ISNULL(CAST(SP.Staffid AS VARCHAR(50)), '') AS StaffId,
                ISNULL(SP.SlotNumber, 'Queue') AS SlotNumber,
                ISNULL(SP.Status, '') AS Status,
                ISNULL(D.plateNumber, '') AS PlateNumber,
                LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS StaffName
            FROM Service_progress AS SP
            LEFT JOIN vehicle_reg AS D ON D.rec = SP.VID
            LEFT JOIN Staff_Tbl AS C ON C.Staffid = SP.Staffid
            WHERE SP.Status = 'On Queue'
               OR (
                   SP.Status IN ('On Progress', 'On going', 'Waiting')
                   AND (SP.Staffid IS NULL OR LTRIM(RTRIM(CAST(SP.Staffid AS VARCHAR(50)))) IN ('', 'QUEUE'))
               )
            ORDER BY SP.TRNumber ASC;"

        Using cmd As New SqlCommand(sql, sqlconn)
            Using reader As SqlDataReader = cmd.ExecuteReader()
                If reader.Read() Then
                    Return New QueueEntryInfo With {
                        .TRNumber = reader("TRNumber").ToString().Trim(),
                        .VID = reader("VID").ToString().Trim(),
                        .StaffId = reader("Staffid").ToString().Trim(),
                        .SlotNumber = reader("SlotNumber").ToString().Trim(),
                        .Status = reader("Status").ToString().Trim(),
                        .PlateNumber = reader("PlateNumber").ToString().Trim(),
                        .StaffName = reader("StaffName").ToString().Trim()
                    }
                End If
            End Using
        End Using

        Return Nothing
    End Function

    Sub restorestafflog(ByVal slotnumber As String)
        EnsureConnectionOpen()

        Dim restoreSql As String = "
            WITH ActiveStaff AS (
                SELECT DISTINCT Staffid
                FROM Service_progress
                WHERE SlotNumber = @SlotNumber AND Status IN ('On Progress', 'On going', 'Waiting')
            ),
            LatestLogs AS (
                SELECT E.Rec, E.staff_id, E.T_stat,
                       ROW_NUMBER() OVER (PARTITION BY E.staff_id ORDER BY E.Rec DESC) AS rn
                FROM Emp_logs AS E
                INNER JOIN ActiveStaff AS A ON A.Staffid = E.staff_id
                WHERE E.T_date = CAST(GETDATE() AS date)
            )
            UPDATE Emp_logs
            SET T_stat = 'IN'
            WHERE Rec IN (SELECT Rec FROM LatestLogs WHERE rn = 1 AND T_stat <> 'OUT');"

        Using cmdLog As New SqlCommand(restoreSql, sqlconn)
            cmdLog.Parameters.AddWithValue("@SlotNumber", slotnumber)
            cmdLog.ExecuteNonQuery()
        End Using
    End Sub

    Sub deleteonprogress(ByVal slotnumber As String)
        EnsureConnectionOpen()

        Dim delSql As String = "DELETE FROM Service_progress WHERE SlotNumber = @SlotNumber"
        Using cmdDel As New SqlCommand(delSql, sqlconn)
            cmdDel.Parameters.AddWithValue("@SlotNumber", slotnumber)
            cmdDel.ExecuteNonQuery()
        End Using
    End Sub

    Sub updateslot(ByVal slotnumber As String)
        EnsureConnectionOpen()

        Dim updSql As String = "UPDATE slot_tbl SET Status = 'Available' WHERE Slot = @SlotNumber"
        Using cmdUpd As New SqlCommand(updSql, sqlconn)
            cmdUpd.Parameters.AddWithValue("@SlotNumber", slotnumber)
            cmdUpd.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        If isModalDialogOpen Then Return

        With Customer_add
            .TopLevel = True
            .AutoNumber()
            .RecordNumber()
            .generateqrcode()
            .addregisterbutton()
            .add_vhcl_registerbutton()
            .readvehicle()
        End With

        ShowLockedDialog(Customer_add)
    End Sub

    Private Sub Button9_Click(sender As Object, e As EventArgs) Handles Button9.Click
        ShowChildFormInPanel(CommissionSumRep, Payment, GenTransaction, GenEmReport, GenComReport, Staff_logs, Customer_Manager, Staff_register, ServiceManagement, Start)
    End Sub

    Private Sub Button10_Click(sender As Object, e As EventArgs) Handles Button10.Click
        ShowChildFormInPanel(UserManagement, Staff_register, Payment, GenTransaction, GenEmReport, GenComReport, CommissionSumRep, Staff_logs, Start, Customer_Manager)
    End Sub
End Class