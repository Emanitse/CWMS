Imports System.ComponentModel
Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.Linq
Imports System.Net
Imports System.Runtime.InteropServices
Imports System.Windows.Forms

Public Class Transaction
    Private tprice As Decimal = 0D
    Private currenttotal As Decimal = 0D
    Private netincome As Decimal = 0D
    Private commission As Decimal = 0D
    Private amountReceived As Decimal = 0D
    Private changeAmount As Decimal = 0D
    Private pymnt As String = ""
    Private blurOverlay As BlurOverlayForm
    Private Const QueueUnassignedStaffId As String = "QUEUE"

    <DllImport("user32.dll", SetLastError:=True)>
    Private Shared Function SetWindowPos(hWnd As IntPtr,
                                         hWndInsertAfter As IntPtr,
                                         X As Integer,
                                         Y As Integer,
                                         cx As Integer,
                                         cy As Integer,
                                         uFlags As UInteger) As Boolean
    End Function

    Private Const SWP_NOSIZE As UInteger = &H1
    Private Const SWP_NOMOVE As UInteger = &H2
    Private Const SWP_NOACTIVATE As UInteger = &H10

    Private NotInheritable Class BlurOverlayForm
        Inherits Form

        Public Sub New(sourceControl As Control,
                       targetBounds As Rectangle,
                       Optional scaleDivisor As Integer = 6,
                       Optional overlayTint As Color = Nothing)
            Dim divisor As Integer = Math.Max(2, scaleDivisor)
            Dim tint As Color = If(overlayTint = Color.Empty, Color.FromArgb(75, 15, 23, 42), overlayTint)

            Dim w As Integer = Math.Max(1, targetBounds.Width)
            Dim h As Integer = Math.Max(1, targetBounds.Height)

            Dim snap As New Bitmap(w, h)
            If sourceControl IsNot Nothing AndAlso Not sourceControl.IsDisposed Then
                sourceControl.DrawToBitmap(snap, New Rectangle(0, 0, w, h))
            Else
                Using gScreen As Graphics = Graphics.FromImage(snap)
                    gScreen.CopyFromScreen(targetBounds.Location, Point.Empty, New Size(w, h))
                End Using
            End If

            Dim smallW As Integer = Math.Max(1, w \ divisor)
            Dim smallH As Integer = Math.Max(1, h \ divisor)
            Dim blurred As New Bitmap(w, h)

            Using smallBmp As New Bitmap(smallW, smallH)
                Using gSmall As Graphics = Graphics.FromImage(smallBmp)
                    gSmall.InterpolationMode = InterpolationMode.HighQualityBilinear
                    gSmall.DrawImage(snap, 0, 0, smallW, smallH)
                End Using

                Using gBlur As Graphics = Graphics.FromImage(blurred)
                    gBlur.InterpolationMode = InterpolationMode.HighQualityBicubic
                    gBlur.DrawImage(smallBmp, 0, 0, blurred.Width, blurred.Height)

                    Using dimBrush As New SolidBrush(tint)
                        gBlur.FillRectangle(dimBrush, 0, 0, blurred.Width, blurred.Height)
                    End Using
                End Using
            End Using

            snap.Dispose()

            Me.FormBorderStyle = FormBorderStyle.None
            Me.ShowInTaskbar = False
            Me.StartPosition = FormStartPosition.Manual
            Me.Location = targetBounds.Location
            Me.Size = New Size(w, h)
            Me.TopMost = False
            Me.BackgroundImage = blurred
            Me.BackgroundImageLayout = ImageLayout.Stretch
        End Sub

        Protected Overrides ReadOnly Property ShowWithoutActivation As Boolean
            Get
                Return True
            End Get
        End Property
    End Class

    Private Function ResolveTargetPanel1() As Control
        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault()
        If dashForm IsNot Nothing AndAlso Not dashForm.IsDisposed Then
            Dim foundInDash = dashForm.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInDash IsNot Nothing AndAlso Not foundInDash.IsDisposed Then
                Return foundInDash
            End If
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Dim foundInOwner = Me.Owner.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInOwner IsNot Nothing AndAlso Not foundInOwner.IsDisposed Then
                Return foundInOwner
            End If
        End If

        Return Nothing
    End Function

    Private Function ResolveBackdropBounds() As Rectangle
        Dim p1 As Control = ResolveTargetPanel1()
        If p1 IsNot Nothing AndAlso p1.Visible AndAlso p1.Width > 0 AndAlso p1.Height > 0 Then
            Return p1.RectangleToScreen(p1.ClientRectangle)
        End If

        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault()
        If dashForm IsNot Nothing AndAlso Not dashForm.IsDisposed Then
            Return New Rectangle(dashForm.PointToScreen(Point.Empty), dashForm.ClientSize)
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Return New Rectangle(Me.Owner.PointToScreen(Point.Empty), Me.Owner.ClientSize)
        End If

        Return Screen.FromRectangle(Me.Bounds).Bounds
    End Function

    Private Sub CenterWithinPanel1()
        Me.StartPosition = FormStartPosition.Manual
        Dim targetRect As Rectangle = ResolveBackdropBounds()
        Dim x As Integer = targetRect.Left + (targetRect.Width - Me.Width) \ 2
        Dim y As Integer = targetRect.Top + (targetRect.Height - Me.Height) \ 2
        Me.Location = New Point(x, y)
    End Sub

    Private Sub SyncBackdropZOrder()
        If blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed AndAlso
           blurOverlay.IsHandleCreated AndAlso Me.IsHandleCreated Then
            SetWindowPos(blurOverlay.Handle, Me.Handle, 0, 0, 0, 0,
                         SWP_NOMOVE Or SWP_NOSIZE Or SWP_NOACTIVATE)
        End If
    End Sub

    Private Sub ShowBlurBackdrop()
        Dim p1 As Control = ResolveTargetPanel1()
        Dim targetBounds As Rectangle = ResolveBackdropBounds()

        If blurOverlay Is Nothing OrElse blurOverlay.IsDisposed Then
            blurOverlay = New BlurOverlayForm(p1, targetBounds)
            blurOverlay.Show()
        Else
            blurOverlay.Bounds = targetBounds
            If Not blurOverlay.Visible Then
                blurOverlay.Show()
            End If
        End If

        SyncBackdropZOrder()
        Me.Activate()
    End Sub

    Private Sub CloseBlurBackdrop()
        If blurOverlay IsNot Nothing Then
            If Not blurOverlay.IsDisposed Then
                If blurOverlay.BackgroundImage IsNot Nothing Then
                    Dim img As Image = blurOverlay.BackgroundImage
                    blurOverlay.BackgroundImage = Nothing
                    img.Dispose()
                End If
                blurOverlay.Close()
                blurOverlay.Dispose()
            End If
            blurOverlay = Nothing
        End If
    End Sub

    Private Sub Transaction_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        EnsureStagedQueueTableExists()
        readvehicle()
        CreatetransactionNo()
        readavailablestaff()
        readslotavailable()
        Button3.Enabled = False
        CenterWithinPanel1()
        ShowBlurBackdrop()
    End Sub

    Private Sub Transaction_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
        SyncBackdropZOrder()
    End Sub

    Private Sub Transaction_Activated(sender As Object, e As EventArgs) Handles Me.Activated
        SyncBackdropZOrder()
    End Sub

    Private Sub Transaction_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
        If Me.Visible AndAlso Not Me.IsDisposed Then
            CenterWithinPanel1()
            ShowBlurBackdrop()
        ElseIf Not Me.Visible AndAlso blurOverlay IsNot Nothing AndAlso Not blurOverlay.IsDisposed Then
            blurOverlay.Hide()
        End If
    End Sub

    Private Sub Transaction_FormClosing(sender As Object, e As FormClosingEventArgs) Handles Me.FormClosing
        CloseBlurBackdrop()
    End Sub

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
                    CreatedAt DATETIME NOT NULL DEFAULT GETDATE()
                );
            END;"
        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

    Public Function HasAvailableSlots() As Boolean
        EnsureConnectionOpen()
        Dim checkSql As String = "SELECT COUNT(*) FROM Slot_tbl WHERE Status = 'Available'"
        Using cmd As New SqlCommand(checkSql, sqlconn)
            Dim availCount As Integer = Convert.ToInt32(cmd.ExecuteScalar())
            Return availCount > 0
        End Using
    End Function

    Sub readslotavailable()
        EnsureConnectionOpen()
        Dim previousSelection As String = ComboBox1.Text.Trim()
        ComboBox1.Items.Clear()

        str = "SELECT Slot FROM Slot_tbl WHERE Status = 'Available' ORDER BY Slot ASC"
        Using cmdSlot As New SqlCommand(str, sqlconn)
            Using drSlot As SqlDataReader = cmdSlot.ExecuteReader()
                While drSlot.Read()
                    ComboBox1.Items.Add(drSlot("Slot").ToString())
                End While
            End Using
        End Using

        ' Keep Queue selectable by the user
        ComboBox1.Items.Add("Queue")

        If Not String.IsNullOrWhiteSpace(previousSelection) AndAlso ComboBox1.Items.Contains(previousSelection) Then
            ComboBox1.SelectedItem = previousSelection
        Else
            ComboBox1.SelectedIndex = -1
            ComboBox1.Text = ""
        End If
    End Sub

    Sub readavailablestaff()
        EnsureConnectionOpen()
        DataGridView3.Rows.Clear()

        str = "WITH LatestLogs AS ( " &
              "    SELECT E.staff_id, E.T_stat, " &
              "           ROW_NUMBER() OVER (PARTITION BY E.staff_id ORDER BY E.Timelog DESC, E.Rec DESC) AS rn " &
              "    FROM Emp_logs AS E " &
              "    WHERE E.T_date = CAST(GETDATE() AS date) " &
              ") " &
              "SELECT S.Staffid, S.Fname, S.Lname, S.Extension, LL.T_stat " &
              "FROM LatestLogs AS LL " &
              "INNER JOIN Staff_Tbl AS S ON S.Staffid = LL.staff_id " &
              "WHERE LL.rn = 1 " &
              "  AND LL.T_stat = 'IN' " &
              "  AND LOWER(LTRIM(RTRIM(ISNULL(S.Status, '')))) NOT IN ('resigned', 'resign') " &
              "  AND NOT EXISTS ( " &
              "      SELECT 1 " &
              "      FROM Service_progress AS SP " &
              "      WHERE SP.Staffid = S.Staffid " &
              "        AND SP.Status IN ('On Progress', 'On going', 'On Queue', 'Waiting') " &
              "  )"

        Using cmdStaff As New SqlCommand(str, sqlconn)
            Using drStaff As SqlDataReader = cmdStaff.ExecuteReader()
                While drStaff.Read()
                    Dim fullName As String = String.Join(" ", {
                        drStaff("Fname").ToString().Trim(),
                        drStaff("Lname").ToString().Trim(),
                        drStaff("Extension").ToString().Trim()
                    }.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))

                    DataGridView3.Rows.Add(drStaff("Staffid"), fullName, drStaff("T_stat"))
                End While
            End Using
        End Using
    End Sub

    Sub CreatetransactionNo()
        EnsureConnectionOpen()
        Dim dt As New DataTable
        Using cmdAuto As New SqlCommand("USP_CWMS_AutoNo", sqlconn)
            cmdAuto.CommandType = CommandType.StoredProcedure
            Using da As New SqlDataAdapter(cmdAuto)
                da.Fill(dt)
            End Using
        End Using

        If dt.Rows.Count > 0 Then
            TextBox1.Text = dt.Rows(0).Item(0).ToString()
        End If
    End Sub

    Sub readvehicle()
        EnsureConnectionOpen()
        DataGridView1.Rows.Clear()

        str = "SELECT V.* " &
              "FROM vehicle_reg AS V " &
              "WHERE V.CID = @CID " &
              "  AND NOT EXISTS ( " &
              "      SELECT 1 " &
              "      FROM Service_progress AS SP " &
              "      WHERE SP.VID = V.rec " &
              "        AND SP.Status IN ('On Progress', 'On going', 'On Queue', 'Waiting') " &
              "  )"

        Using cmdVeh As New SqlCommand(str, sqlconn)
            cmdVeh.Parameters.AddWithValue("@CID", TextBox2.Text)
            Using drVeh As SqlDataReader = cmdVeh.ExecuteReader()
                While drVeh.Read()
                    DataGridView1.Rows.Add(
                        drVeh("rec"),
                        drVeh("plateNumber"),
                        drVeh("v_type"),
                        drVeh("v_size"),
                        drVeh("v_color").ToString() & " " & drVeh("v_model").ToString()
                    )
                End While
            End Using
        End Using
    End Sub

    Private Sub ResetTransactionInputs()
        TextBox2.Clear()
        TextBox3.Clear()
        TextBox4.Clear()
        DataGridView1.Rows.Clear()
        DataGridView2.Rows.Clear()
        Label10.Text = "0"
        Label12.Text = "0.00"
        Label15.Text = "0.00"
        currenttotal = 0D
        tprice = 0D
        netincome = 0D
        commission = 0D
        amountReceived = 0D
        changeAmount = 0D
        pymnt = ""
        Button3.Enabled = False
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        SelectCustomer.ShowDialog()
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        If DataGridView1.Rows.Count = 0 Then
            MsgBox("Please select a vehicle first.", MsgBoxStyle.Exclamation, "No Vehicle Selected")
        Else
            SelectService.ShowDialog()
        End If
    End Sub

    Private Sub DataGridView2_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView2.CellContentClick
        If e.ColumnIndex = 3 Then
            Dim confirm = MsgBox("Are you sure you want to remove this service?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Removal")
            If confirm = MsgBoxResult.Yes Then
                DataGridView2.Rows.RemoveAt(e.RowIndex)
                updatetotals()
            End If
        End If
    End Sub

    Sub updatetotals()
        Label10.Text = DataGridView2.Rows.Count.ToString()
        tprice = 0D
        currenttotal = 0D
        For Each x As DataGridViewRow In DataGridView2.Rows
            currenttotal += Convert.ToDecimal(x.Cells(2).Value)
        Next
        Label12.Text = currenttotal.ToString("N2")
    End Sub

    Private Sub DataGridView1_SelectionChanged(sender As Object, e As EventArgs) Handles DataGridView1.SelectionChanged
        DataGridView2.Rows.Clear()
        Label10.Text = "0"
        Label12.Text = "0.00"
        Label15.Text = "0.00"
        amountReceived = 0D
        changeAmount = 0D
        Button3.Enabled = False
    End Sub

    Private Sub DataGridView3_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView3.CellContentClick
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged
    End Sub

    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        CloseBlurBackdrop()
        ResetTransactionInputs()
        Me.Close()
    End Sub

    Private Sub TextBox4_TextChanged(sender As Object, e As EventArgs) Handles TextBox4.TextChanged
    End Sub

    Private Sub TextBox4_Validated(sender As Object, e As EventArgs) Handles TextBox4.Validated
        Dim tpriceVal As Decimal = currenttotal
        Dim payment As Decimal = 0D

        If Not Decimal.TryParse(TextBox4.Text, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.CurrentCulture, payment) Then
            payment = CDec(Val(TextBox4.Text))
        End If

        amountReceived = payment
        pymnt = payment.ToString("N2")
        changeAmount = payment - tpriceVal

        If DataGridView2.Rows.Count = 0 OrElse tpriceVal <= 0D Then
            changeAmount = 0D
            Label15.Text = "0.00"
            Button3.Enabled = False
        ElseIf changeAmount < 0D Then
            changeAmount = 0D
            Label15.Text = "0.00"
            Button3.Enabled = False
            MsgBox(payment.ToString("N2") & " is not enough to pay the total amount of " & tpriceVal.ToString("N2"), MsgBoxStyle.Exclamation, "Insufficient Payment")
        Else
            Label15.Text = changeAmount.ToString("N2")
            Button3.Enabled = True
            TextBox4.Text = payment.ToString("N2")
        End If
    End Sub

    Sub computecommision()
        netincome = currenttotal * 0.7D
        commission = currenttotal * 0.3D
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        If DataGridView1.CurrentRow Is Nothing Then
            MsgBox("Please select a vehicle first.", MsgBoxStyle.Exclamation, "No Vehicle Selected")
            Return
        End If
        If DataGridView2.Rows.Count = 0 OrElse currenttotal <= 0D Then
            Button3.Enabled = False
            MsgBox("Please select at least one service before proceeding with the transaction.", MsgBoxStyle.Exclamation, "No Service Selected")
            Return
        End If
        If String.IsNullOrWhiteSpace(ComboBox1.Text) OrElse ComboBox1.SelectedIndex < 0 Then
            MsgBox("Please select a slot or Queue from the list.", MsgBoxStyle.Exclamation, "Slot Required")
            Return
        End If

        Dim chosenSlot As String = ComboBox1.Text.Trim()

        ' Refresh slot availability right at transaction time
        readslotavailable()
        If Not ComboBox1.Items.Contains(chosenSlot) Then
            MsgBox("The selected slot (" & chosenSlot & ") is no longer available. Please choose another slot.", MsgBoxStyle.Exclamation, "Slot Unavailable")
            Return
        End If
        ComboBox1.SelectedItem = chosenSlot

        Dim isQueueSelected As Boolean = (chosenSlot = "Queue")
        Dim hasFreeStaffRows As Boolean = (DataGridView3.Rows.Count > 0)

        ' Only block Queue when slots are open AND staff are available to take a slot
        If isQueueSelected AndAlso HasAvailableSlots() AndAlso hasFreeStaffRows Then
            MsgBox("Slots and available staff are ready. Please select an available slot and staff member instead of Queue.", MsgBoxStyle.Exclamation, "Slots & Staff Available")
            Return
        End If

        ' Require selecting a staff member when available staff exist; allow selecting a slot or Queue without staff when none are available
        If hasFreeStaffRows AndAlso DataGridView3.SelectedRows.Count = 0 Then
            MsgBox("Please select a staff member.", MsgBoxStyle.Exclamation, "No Staff Selected")
            Return
        End If

        If amountReceived = 0D AndAlso Not String.IsNullOrWhiteSpace(TextBox4.Text) Then
            Dim parsedPay As Decimal = 0D
            If Not Decimal.TryParse(TextBox4.Text, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.CurrentCulture, parsedPay) Then
                parsedPay = CDec(Val(TextBox4.Text))
            End If
            amountReceived = parsedPay
            changeAmount = Math.Max(0D, parsedPay - currenttotal)
        End If

        Dim i As Integer = DataGridView1.CurrentRow.Index
        Dim vid As String = DataGridView1.Item(0, i).Value.ToString()
        Dim plateNo As String = If(DataGridView1.Item(1, i).Value, "").ToString().Trim()
        Dim currentTrNo As String = TextBox1.Text.Trim()
        computecommision()

        ' Only write to Transaction_tbl, Transaction_receipt, and Commission_tbl when service starts in a slot with an assigned staff member
        Dim startsServiceNow As Boolean = (Not isQueueSelected) AndAlso (DataGridView3.SelectedRows.Count > 0)
        Dim placedInWaitingSlot As Boolean = False

        If Not startsServiceNow Then
            Dim stagedStaffId As String = If(DataGridView3.SelectedRows.Count > 0,
                                              DataGridView3.SelectedRows(0).Cells(0).Value.ToString(),
                                              QueueUnassignedStaffId)
            savestagedtransaction(stagedStaffId, vid)

            If isQueueSelected Then
                saveprogress(stagedStaffId, "Queue", "On Queue", vid)
            Else
                saveprogress(stagedStaffId, chosenSlot, "Waiting", vid)
                updateslot(chosenSlot)
                placedInWaitingSlot = True
            End If
        Else
            For Each r As DataGridViewRow In DataGridView3.SelectedRows
                Dim selectedStaffId As String = r.Cells(0).Value.ToString()
                transaction(selectedStaffId)
                savecommision(selectedStaffId)
                saveprogress(selectedStaffId, chosenSlot, "On Progress", vid)
            Next

            For Each x As DataGridViewRow In DataGridView2.Rows
                treceipt(x.Cells(0).Value.ToString(), Convert.ToDecimal(x.Cells(2).Value))
            Next

            updateslot(chosenSlot)
        End If

        readslotavailable()
        readavailablestaff()

        ' Show receipt immediately only when service already started; queued/waiting jobs show receipt when service is done
        If startsServiceNow Then
            TransactionReceipt.ShowReceiptForTransaction(currentTrNo)
        End If

        ResetTransactionInputs()
        CreatetransactionNo()

        If Application.OpenForms().OfType(Of Dashboard)().Any() Then
            Dim dash As Dashboard = Application.OpenForms().OfType(Of Dashboard)().First()
            dash.MarkWaitingTransactionAsNotified(currentTrNo)
            dash.loadslots()
        End If

        If placedInWaitingSlot Then
            MessageBox.Show(
                Me,
                $"Vehicle [{If(String.IsNullOrWhiteSpace(plateNo), "Client", plateNo)}] (TR: {currentTrNo}) has been placed in {chosenSlot} and is Waiting for Staff.",
                "Waiting for Staff",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            SyncBackdropZOrder()
            Me.Activate()
        End If
    End Sub

    Private Sub savestagedtransaction(ByVal staffid As String, ByVal vid As String)
        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()
        Dim totalServiceCount As Integer = Convert.ToInt32(Val(Label10.Text))

        Dim svcLines As New List(Of String)()
        For Each x As DataGridViewRow In DataGridView2.Rows
            If x.IsNewRow Then Continue For
            Dim svcCode As String = If(x.Cells(0).Value, "").ToString().Replace("|", "").Replace(";", "")
            Dim svcPrice As Decimal = Convert.ToDecimal(x.Cells(2).Value)
            svcLines.Add($"{svcCode}|{svcPrice.ToString(System.Globalization.CultureInfo.InvariantCulture)}")
        Next
        Dim serializedServices As String = String.Join(";", svcLines)

        Dim stageSql As String = "
            IF EXISTS (SELECT 1 FROM Staged_Queue_Transactions WHERE TRNumber = @TRNumber)
                UPDATE Staged_Queue_Transactions
                SET VID = @VID,
                    CID = @CID,
                    TotalService = @TotalService,
                    TotalAmount = @TotalAmount,
                    AmountReceived = @AmountReceived,
                    ChangeAmount = @ChangeAmount,
                    NetAmount = @NetAmount,
                    UserStamp = @UserStamp,
                    ServicesJson = @ServicesJson
                WHERE TRNumber = @TRNumber
            ELSE
                INSERT INTO Staged_Queue_Transactions
                    (TRNumber, VID, CID, TotalService, TotalAmount, AmountReceived, ChangeAmount, NetAmount, UserStamp, ServicesJson)
                VALUES
                    (@TRNumber, @VID, @CID, @TotalService, @TotalAmount, @AmountReceived, @ChangeAmount, @NetAmount, @UserStamp, @ServicesJson);"

        Using cmdStage As New SqlCommand(stageSql, sqlconn)
            With cmdStage.Parameters
                .AddWithValue("@TRNumber", TextBox1.Text)
                .AddWithValue("@VID", vid)
                .AddWithValue("@CID", TextBox2.Text)
                .AddWithValue("@TotalService", totalServiceCount)
                .AddWithValue("@TotalAmount", currenttotal)
                .AddWithValue("@AmountReceived", amountReceived)
                .AddWithValue("@ChangeAmount", changeAmount)
                .AddWithValue("@NetAmount", netincome)
                .AddWithValue("@UserStamp", If(Fname, ""))
                .AddWithValue("@ServicesJson", serializedServices)
            End With
            cmdStage.ExecuteNonQuery()
        End Using
    End Sub

    Sub transaction(ByVal staffid As String)
        EnsureConnectionOpen()
        Dim totalServiceCount As Integer = Convert.ToInt32(Val(Label10.Text))

        query = "INSERT INTO Transaction_tbl (TransactionNumber,CID,StaffId,TotalService,TotalAmount,AmountReceived,Change,NetAmount,TransactionDate,UserStamp) VALUES " &
                "(@TransactionNumber,@CID,@StaffId,@TotalService,@TotalAmount,@AmountReceived,@Change,@NetAmount,@TransactionDate,@UserStamp)"
        Using cmdTrx As New SqlCommand(query, sqlconn)
            With cmdTrx.Parameters
                .AddWithValue("@TransactionNumber", TextBox1.Text)
                .AddWithValue("@CID", TextBox2.Text)
                .AddWithValue("@StaffId", staffid)
                .AddWithValue("@TotalService", totalServiceCount)
                .AddWithValue("@TotalAmount", currenttotal)
                .AddWithValue("@AmountReceived", amountReceived)
                .AddWithValue("@Change", changeAmount)
                .AddWithValue("@NetAmount", netincome)
                .AddWithValue("@TransactionDate", Date.Now)
                .AddWithValue("@UserStamp", If(Fname, ""))
            End With
            cmdTrx.ExecuteNonQuery()
        End Using
    End Sub

    Sub treceipt(ByVal SVC As String, ByVal prc As Decimal)
        EnsureConnectionOpen()
        query = "INSERT INTO Transaction_receipt (TransactionNumber, SVC, Price) VALUES (@TransactionNumber, @SVC, @Price)"
        Using cmdRec As New SqlCommand(query, sqlconn)
            With cmdRec.Parameters
                .AddWithValue("@TransactionNumber", TextBox1.Text)
                .AddWithValue("@SVC", SVC)
                .AddWithValue("@Price", prc)
            End With
            cmdRec.ExecuteNonQuery()
        End Using
    End Sub

    Sub savecommision(ByVal staffid As String)
        EnsureConnectionOpen()
        query = "INSERT INTO Commission_tbl (TransactionNumber,ServiceDate,Staffid,commission,status) VALUES " &
                "(@TransactionNumber,@ServiceDate,@Staffid,@commission,@status)"
        Using cmdCom As New SqlCommand(query, sqlconn)
            With cmdCom.Parameters
                .AddWithValue("@TransactionNumber", TextBox1.Text)
                .AddWithValue("@ServiceDate", Date.Now)
                .AddWithValue("@Staffid", staffid)
                .AddWithValue("@commission", commission)
                .AddWithValue("@status", "Pending")
            End With
            cmdCom.ExecuteNonQuery()
        End Using
    End Sub

    Sub updateslot(Optional ByVal slotName As String = "")
        EnsureConnectionOpen()
        Dim targetSlot As String = If(String.IsNullOrWhiteSpace(slotName), ComboBox1.Text, slotName)
        If String.IsNullOrWhiteSpace(targetSlot) OrElse targetSlot = "Queue" Then Return

        query = "UPDATE slot_tbl SET Status = 'Occupied' WHERE Slot = @Slot"
        Using cmdUpd As New SqlCommand(query, sqlconn)
            cmdUpd.Parameters.AddWithValue("@Slot", targetSlot)
            cmdUpd.ExecuteNonQuery()
        End Using
    End Sub

    Sub saveprogress(ByVal staffid As String, ByVal slotnumber As String, ByVal status As String, ByVal vid As String)
        EnsureConnectionOpen()
        query = "INSERT INTO Service_progress (TRNumber, Staffid, SlotNumber, Status, VID) VALUES (@TRNumber, @Staffid, @SlotNumber, @Status, @VID)"
        Using cmdProg As New SqlCommand(query, sqlconn)
            With cmdProg.Parameters
                .AddWithValue("@TRNumber", TextBox1.Text)
                .AddWithValue("@Staffid", staffid)
                .AddWithValue("@SlotNumber", slotnumber)
                .AddWithValue("@Status", status)
                .AddWithValue("@VID", vid)
            End With
            cmdProg.ExecuteNonQuery()
        End Using
    End Sub

    Sub updatestafflogstatus(ByVal staffid As String, ByVal newStat As String)
        EnsureConnectionOpen()
        query = "WITH LatestLog AS ( " &
                "    SELECT TOP 1 Rec " &
                "    FROM Emp_logs " &
                "    WHERE staff_id = @staff_id AND T_date = CAST(GETDATE() AS date) " &
                "    ORDER BY Rec DESC " &
                ") " &
                "UPDATE Emp_logs " &
                "SET T_stat = @T_stat " &
                "WHERE Rec IN (SELECT Rec FROM LatestLog)"

        Using cmdLog As New SqlCommand(query, sqlconn)
            cmdLog.Parameters.AddWithValue("@staff_id", staffid)
            cmdLog.Parameters.AddWithValue("@T_stat", newStat)
            cmdLog.ExecuteNonQuery()
        End Using
    End Sub
End Class