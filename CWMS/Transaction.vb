Imports System.ComponentModel
Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Globalization
Imports System.Linq
Imports System.Net
Imports System.Runtime.InteropServices
Imports System.Text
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
    Private suppressVehicleSelectionReset As Boolean = False
    Private suppressPaymentTextEvents As Boolean = False
    Private plateButtonWired As Boolean = False
    Private isPlateDialogOpen As Boolean = False

    ' In-place Edit Mode state
    Private isEditServiceMode As Boolean = False
    Private editingTrNumber As String = ""
    Private editingVid As String = ""
    Private editingSlotNumber As String = ""
    Private editingStaffId As String = ""
    Private editingStatus As String = ""
    Private originalButton3Text As String = ""
    Private initialEditServicesSignature As String = ""
    Private initialEditPaymentAmount As Decimal = 0D

    ' Post-Completion Payment Mode state
    Private isPaymentCompletionMode As Boolean = False
    Private completionTrNumber As String = ""
    Private completionVid As String = ""
    Private completionSlotNumber As String = ""
    Private completionStaffId As String = ""
    Private completionSucceeded As Boolean = False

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

    Private Sub EnsureSelectPlateButton()
        If plateButtonWired Then Return

        Dim existing = Me.Controls.Find("btnSelectPlate", True).FirstOrDefault()
        If existing IsNot Nothing Then
            RemoveHandler existing.Click, AddressOf SelectPlateButton_Click
            AddHandler existing.Click, AddressOf SelectPlateButton_Click
            plateButtonWired = True
            Return
        End If

        If Button1 IsNot Nothing AndAlso Button1.Parent IsNot Nothing Then
            Dim btnPlate As New Button With {
                .Name = "btnSelectPlate",
                .Text = "Select Plate",
                .Size = New Size(Math.Max(95, Button1.Width), Button1.Height),
                .Location = New Point(Button1.Left, Button1.Bottom + 4),
                .Font = Button1.Font,
                .UseVisualStyleBackColor = True
            }
            Button1.Parent.Controls.Add(btnPlate)
            RemoveHandler btnPlate.Click, AddressOf SelectPlateButton_Click
            AddHandler btnPlate.Click, AddressOf SelectPlateButton_Click
            plateButtonWired = True
        End If
    End Sub

    Private Function EnsureVehicleSelectedForServices() As Boolean
        If DataGridView1 Is Nothing Then Return False

        Dim targetRow As DataGridViewRow = DataGridView1.CurrentRow
        If targetRow Is Nothing OrElse targetRow.IsNewRow Then
            If DataGridView1.SelectedRows.Count > 0 Then
                targetRow = DataGridView1.SelectedRows.Cast(Of DataGridViewRow)().FirstOrDefault(Function(r) Not r.IsNewRow)
            End If
        End If

        If targetRow Is Nothing OrElse targetRow.IsNewRow Then
            targetRow = DataGridView1.Rows.Cast(Of DataGridViewRow)().FirstOrDefault(Function(r) Not r.IsNewRow)
        End If

        If targetRow Is Nothing Then Return False

        If Not targetRow.Selected Then
            DataGridView1.ClearSelection()
            targetRow.Selected = True
        End If

        If DataGridView1.Visible AndAlso (DataGridView1.CurrentRow Is Nothing OrElse DataGridView1.CurrentRow.Index <> targetRow.Index) Then
            Dim visibleCell = targetRow.Cells.Cast(Of DataGridViewCell)().
                FirstOrDefault(Function(c) c.Visible AndAlso c.OwningColumn IsNot Nothing AndAlso c.OwningColumn.Visible)
            If visibleCell IsNot Nothing Then
                DataGridView1.CurrentCell = visibleCell
            End If
        End If

        Return (DataGridView1.CurrentRow IsNot Nothing AndAlso Not DataGridView1.CurrentRow.IsNewRow) OrElse targetRow.Selected
    End Function

    Private Sub SetEditModeControls(ByVal active As Boolean)
        isEditServiceMode = active

        If String.IsNullOrEmpty(originalButton3Text) AndAlso Button3 IsNot Nothing Then
            originalButton3Text = Button3.Text
        End If

        Dim btnPlate = Me.Controls.Find("btnSelectPlate", True).FirstOrDefault()
        If btnPlate IsNot Nothing Then
            btnPlate.Enabled = Not active AndAlso Not isPaymentCompletionMode
        End If

        If Button1 IsNot Nothing Then Button1.Enabled = Not active AndAlso Not isPaymentCompletionMode
        If Button2 IsNot Nothing Then Button2.Enabled = Not isPaymentCompletionMode
        If DataGridView1 IsNot Nothing Then DataGridView1.Enabled = Not active AndAlso Not isPaymentCompletionMode
        If DataGridView2 IsNot Nothing Then DataGridView2.Enabled = Not isPaymentCompletionMode
        If ComboBox1 IsNot Nothing Then ComboBox1.Enabled = Not active AndAlso Not isPaymentCompletionMode
        If DataGridView3 IsNot Nothing Then DataGridView3.Enabled = Not active AndAlso Not isPaymentCompletionMode

        If isPaymentCompletionMode Then
            If TextBox4 IsNot Nothing Then
                TextBox4.Enabled = True
                TextBox4.ReadOnly = False
            End If
            If Button3 IsNot Nothing Then
                Button3.Text = "Complete"
            End If
        ElseIf active Then
            If TextBox4 IsNot Nothing Then
                TextBox4.Enabled = False
                TextBox4.ReadOnly = True
            End If
            If Button3 IsNot Nothing Then
                Button3.Text = "Update Service"
            End If
        Else
            If TextBox4 IsNot Nothing Then
                TextBox4.Enabled = False
                TextBox4.ReadOnly = True
            End If
            If Button3 IsNot Nothing Then
                Button3.Text = If(String.IsNullOrWhiteSpace(originalButton3Text), "Process", originalButton3Text)
            End If
        End If
    End Sub

    Private Sub ExitEditServiceMode()
        editingTrNumber = ""
        editingVid = ""
        editingSlotNumber = ""
        editingStaffId = ""
        editingStatus = ""
        initialEditServicesSignature = ""
        initialEditPaymentAmount = 0D
        If Not isPaymentCompletionMode Then
            SetEditModeControls(False)
        End If
    End Sub

    Private Sub ExitPaymentCompletionMode()
        isPaymentCompletionMode = False
        completionTrNumber = ""
        completionVid = ""
        completionSlotNumber = ""
        completionStaffId = ""
        completionSucceeded = False
        SetEditModeControls(False)
    End Sub

    Private Sub EnsureRemoveButtonTextOnGrid2(Optional ByVal rowIndex As Integer = -1)
        If DataGridView2 Is Nothing OrElse DataGridView2.Columns.Count <= 3 Then Return

        Dim btnCol As DataGridViewButtonColumn = TryCast(DataGridView2.Columns(3), DataGridViewButtonColumn)
        If btnCol IsNot Nothing Then
            btnCol.HeaderText = "Remove"
            btnCol.Text = "Remove"
            btnCol.UseColumnTextForButtonValue = True
        End If

        If rowIndex >= 0 AndAlso rowIndex < DataGridView2.Rows.Count Then
            Dim r As DataGridViewRow = DataGridView2.Rows(rowIndex)
            If Not r.IsNewRow AndAlso (r.Cells(3).Value Is Nothing OrElse String.IsNullOrWhiteSpace(r.Cells(3).Value.ToString())) Then
                r.Cells(3).Value = "Remove"
            End If
        Else
            For Each r As DataGridViewRow In DataGridView2.Rows
                If r.IsNewRow Then Continue For
                If r.Cells(3).Value Is Nothing OrElse String.IsNullOrWhiteSpace(r.Cells(3).Value.ToString()) Then
                    r.Cells(3).Value = "Remove"
                End If
            Next
        End If
    End Sub

    Private Function SanitizePaymentInput(ByVal rawText As String) As String
        If String.IsNullOrEmpty(rawText) Then Return ""

        Dim sb As New StringBuilder(rawText.Length)
        Dim seenDot As Boolean = False

        For Each ch As Char In rawText
            If Char.IsDigit(ch) Then
                sb.Append(ch)
            ElseIf ch = "."c AndAlso Not seenDot Then
                seenDot = True
                If sb.Length = 0 Then
                    sb.Append("0"c)
                End If
                sb.Append(ch)
            End If
        Next

        Return sb.ToString()
    End Function

    Private Function FormatPaymentWhileTyping(ByVal rawText As String) As String
        Dim clean As String = SanitizePaymentInput(rawText)
        If String.IsNullOrEmpty(clean) Then Return ""

        Dim hasDot As Boolean = clean.Contains("."c)
        Dim parts = clean.Split("."c)
        Dim intDigits As String = parts(0)
        Dim decDigits As String = If(parts.Length > 1, parts(1), "")

        Dim intVal As Decimal
        Dim formattedInt As String
        If Decimal.TryParse(intDigits, NumberStyles.None, CultureInfo.InvariantCulture, intVal) Then
            formattedInt = intVal.ToString("#,##0", CultureInfo.InvariantCulture)
        Else
            formattedInt = intDigits
        End If

        If hasDot Then
            Return formattedInt & "." & decDigits
        End If

        Return formattedInt
    End Function

    Private Sub EvaluatePaymentAndButtonState(ByVal showInsufficientPrompt As Boolean,
                                              ByVal formatOnValid As Boolean)
        Dim activeServiceCount As Integer = DataGridView2.Rows.Cast(Of DataGridViewRow)().Count(Function(r) Not r.IsNewRow)
        Dim tpriceVal As Decimal = currenttotal

        If Not isPaymentCompletionMode Then
            ' Payment box stays disabled during initial entry and Change Service until the service finishes
            amountReceived = If(isEditServiceMode, initialEditPaymentAmount, 0D)
            changeAmount = If(isEditServiceMode AndAlso amountReceived >= tpriceVal AndAlso tpriceVal > 0D,
                              amountReceived - tpriceVal,
                              0D)
            pymnt = amountReceived.ToString("N2")
            Label15.Text = changeAmount.ToString("N2")
            TextBox4.Enabled = False
            TextBox4.ReadOnly = True
            Button3.Enabled = (activeServiceCount > 0 AndAlso tpriceVal > 0D)
            Return
        End If

        TextBox4.Enabled = True
        TextBox4.ReadOnly = False

        Dim cleanText As String = SanitizePaymentInput(TextBox4.Text)
        Dim payment As Decimal = 0D
        Dim hasNumericPayment As Boolean = Decimal.TryParse(cleanText, NumberStyles.Any, CultureInfo.InvariantCulture, payment)

        If Not hasNumericPayment Then
            payment = 0D
        End If

        amountReceived = payment
        pymnt = payment.ToString("N2")
        changeAmount = payment - tpriceVal

        If activeServiceCount = 0 OrElse tpriceVal <= 0D Then
            changeAmount = 0D
            Label15.Text = "0.00"
            Button3.Enabled = False
        ElseIf String.IsNullOrEmpty(cleanText) OrElse Not hasNumericPayment Then
            changeAmount = 0D
            Label15.Text = "0.00"
            Button3.Enabled = False
        ElseIf changeAmount < 0D Then
            changeAmount = 0D
            Label15.Text = "0.00"
            Button3.Enabled = False
            If showInsufficientPrompt Then
                MsgBox(payment.ToString("N2") & " is not enough to pay the total amount of " & tpriceVal.ToString("N2"),
                       MsgBoxStyle.Exclamation,
                       "Insufficient Payment")
            End If
        Else
            Label15.Text = changeAmount.ToString("N2")
            Button3.Enabled = True
            If formatOnValid AndAlso Not String.Equals(TextBox4.Text, payment.ToString("N2"), StringComparison.Ordinal) Then
                suppressPaymentTextEvents = True
                Try
                    TextBox4.Text = payment.ToString("N2")
                Finally
                    suppressPaymentTextEvents = False
                End Try
            End If
        End If
    End Sub

    Public Function OpenPaymentCompletionForTransaction(ByVal trNumber As String,
                                                      ByVal slotNumber As String,
                                                      ByVal staffId As String,
                                                      Optional ByVal ownerForm As Form = Nothing) As Boolean
        Dim cleanTr As String = If(trNumber, "").Trim()
        If String.IsNullOrWhiteSpace(cleanTr) Then Return False

        If String.IsNullOrEmpty(originalButton3Text) AndAlso Button3 IsNot Nothing Then
            originalButton3Text = Button3.Text
        End If

        If ownerForm IsNot Nothing AndAlso Not ownerForm.IsDisposed Then
            Me.Owner = ownerForm
        End If

        Connect()
        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()
        EnsureSelectPlateButton()

        isEditServiceMode = False
        isPaymentCompletionMode = True
        completionSucceeded = False
        completionTrNumber = cleanTr
        completionSlotNumber = If(slotNumber, "").Trim()
        completionStaffId = If(staffId, "").Trim()

        Dim vid As String = ""
        Dim cid As String = ""
        Dim servicesList As New List(Of Tuple(Of String, String, Decimal))()
        Dim isStaged As Boolean = False

        Dim spSql As String = "
            SELECT TOP 1
                ISNULL(CAST(VID AS VARCHAR(50)), '') AS VID,
                ISNULL(CAST(Staffid AS VARCHAR(50)), '') AS StaffId,
                ISNULL(SlotNumber, '') AS SlotNumber
            FROM Service_progress
            WHERE TRNumber = @TRNumber
              AND Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmdSp As New SqlCommand(spSql, sqlconn)
            cmdSp.Parameters.AddWithValue("@TRNumber", cleanTr)
            Using rdr As SqlDataReader = cmdSp.ExecuteReader()
                If rdr.Read() Then
                    vid = rdr("VID").ToString().Trim()
                    If String.IsNullOrWhiteSpace(completionStaffId) Then
                        completionStaffId = rdr("StaffId").ToString().Trim()
                    End If
                    If String.IsNullOrWhiteSpace(completionSlotNumber) Then
                        completionSlotNumber = rdr("SlotNumber").ToString().Trim()
                    End If
                End If
            End Using
        End Using

        completionVid = vid

        Dim stageSql As String = "
            SELECT TOP 1
                ISNULL(CAST(VID AS VARCHAR(50)), '') AS VID,
                ISNULL(CAST(CID AS VARCHAR(50)), '') AS CID,
                ISNULL(ServicesJson, '') AS ServicesJson
            FROM Staged_Queue_Transactions
            WHERE TRNumber = @TRNumber;"

        Using cmdStage As New SqlCommand(stageSql, sqlconn)
            cmdStage.Parameters.AddWithValue("@TRNumber", cleanTr)
            Using rdr As SqlDataReader = cmdStage.ExecuteReader()
                If rdr.Read() Then
                    isStaged = True
                    If String.IsNullOrWhiteSpace(completionVid) Then
                        completionVid = rdr("VID").ToString().Trim()
                    End If
                    cid = rdr("CID").ToString().Trim()
                    Dim rawServices As String = rdr("ServicesJson").ToString()
                    For Each pair In rawServices.Split(";"c)
                        If String.IsNullOrWhiteSpace(pair) Then Continue For
                        Dim parts = pair.Split("|"c)
                        If parts.Length >= 2 Then
                            Dim svcCode As String = parts(0).Trim()
                            Dim svcPrice As Decimal
                            If Decimal.TryParse(parts(1), NumberStyles.Any, CultureInfo.InvariantCulture, svcPrice) AndAlso
                               Not String.IsNullOrWhiteSpace(svcCode) Then
                                servicesList.Add(Tuple.Create(svcCode, svcCode, svcPrice))
                            End If
                        End If
                    Next
                End If
            End Using
        End Using

        If Not isStaged Then
            Dim trSql As String = "
                SELECT TOP 1
                    ISNULL(CAST(CID AS VARCHAR(50)), '') AS CID
                FROM Transaction_tbl
                WHERE TransactionNumber = @TRNumber;"

            Using cmdTr As New SqlCommand(trSql, sqlconn)
                cmdTr.Parameters.AddWithValue("@TRNumber", cleanTr)
                Dim objCid = cmdTr.ExecuteScalar()
                If objCid IsNot Nothing AndAlso Not IsDBNull(objCid) Then
                    cid = objCid.ToString().Trim()
                End If
            End Using

            Dim recSql As String = "
                SELECT TR.SVC, ISNULL(TR.Price, 0) AS Price
                FROM Transaction_receipt AS TR
                WHERE TR.TransactionNumber = @TRNumber;"

            Using cmdRec As New SqlCommand(recSql, sqlconn)
                cmdRec.Parameters.AddWithValue("@TRNumber", cleanTr)
                Using rdr As SqlDataReader = cmdRec.ExecuteReader()
                    While rdr.Read()
                        Dim svcCode As String = rdr("SVC").ToString().Trim()
                        Dim svcPrice As Decimal = Convert.ToDecimal(rdr("Price"))
                        servicesList.Add(Tuple.Create(svcCode, svcCode, svcPrice))
                    End While
                End Using
            End Using
        End If

        Dim resolvedServices As New List(Of Tuple(Of String, String, Decimal))()
        For Each item In servicesList
            Dim svcName As String = ResolveServiceDisplayName(item.Item1)
            resolvedServices.Add(Tuple.Create(item.Item1, svcName, item.Item3))
        Next

        Dim customerName As String = ""
        If Not String.IsNullOrWhiteSpace(cid) Then
            Dim custSql As String = "
                SELECT TOP 1
                    LTRIM(RTRIM(CONCAT(ISNULL(Fname, ''), ' ', ISNULL(Mname, ''), ' ', ISNULL(Lname, ''), ' ', ISNULL(Extension, '')))) AS FullName
                FROM Customer_tbl
                WHERE CID = @CID;"
            Using cmdCust As New SqlCommand(custSql, sqlconn)
                cmdCust.Parameters.AddWithValue("@CID", cid)
                Dim obj = cmdCust.ExecuteScalar()
                If obj IsNot Nothing AndAlso Not IsDBNull(obj) Then
                    customerName = obj.ToString().Trim()
                End If
            End Using
        End If

        suppressVehicleSelectionReset = True
        suppressPaymentTextEvents = True
        Try
            TextBox1.Text = cleanTr
            TextBox2.Text = cid
            TextBox3.Text = customerName

            DataGridView1.Rows.Clear()
            If Not String.IsNullOrWhiteSpace(completionVid) Then
                Dim vehSql As String = "
                    SELECT TOP 1 rec, plateNumber, v_type, v_size, v_color, v_model
                    FROM vehicle_reg
                    WHERE rec = @VID;"
                Using cmdVeh As New SqlCommand(vehSql, sqlconn)
                    cmdVeh.Parameters.AddWithValue("@VID", completionVid)
                    Using rdr As SqlDataReader = cmdVeh.ExecuteReader()
                        If rdr.Read() Then
                            DataGridView1.Rows.Add(
                                rdr("rec"),
                                rdr("plateNumber"),
                                rdr("v_type"),
                                rdr("v_size"),
                                rdr("v_color").ToString() & " " & rdr("v_model").ToString()
                            )
                        End If
                    End Using
                End Using

                If DataGridView1.Rows.Count > 0 Then
                    DataGridView1.ClearSelection()
                    DataGridView1.Rows(0).Selected = True
                    If DataGridView1.Rows(0).Cells.Count > 1 Then
                        DataGridView1.CurrentCell = DataGridView1.Rows(0).Cells(1)
                    End If
                End If
            End If

            DataGridView2.Rows.Clear()
            For Each svc In resolvedServices
                DataGridView2.Rows.Add(svc.Item1, svc.Item2, svc.Item3.ToString("N2"), "Remove")
            Next
            EnsureRemoveButtonTextOnGrid2()

            ComboBox1.Items.Clear()
            If Not String.IsNullOrWhiteSpace(completionSlotNumber) Then
                ComboBox1.Items.Add(completionSlotNumber)
                ComboBox1.SelectedItem = completionSlotNumber
            End If

            DataGridView3.Rows.Clear()
            If Not String.IsNullOrWhiteSpace(completionStaffId) AndAlso
               Not String.Equals(completionStaffId, QueueUnassignedStaffId, StringComparison.OrdinalIgnoreCase) Then
                Dim stfSql As String = "
                    SELECT TOP 1 Staffid, Fname, Lname, Extension
                    FROM Staff_Tbl
                    WHERE Staffid = @StaffId;"
                Using cmdStf As New SqlCommand(stfSql, sqlconn)
                    cmdStf.Parameters.AddWithValue("@StaffId", completionStaffId)
                    Using rdr As SqlDataReader = cmdStf.ExecuteReader()
                        If rdr.Read() Then
                            Dim fullName As String = String.Join(" ", {
                                rdr("Fname").ToString().Trim(),
                                rdr("Lname").ToString().Trim(),
                                rdr("Extension").ToString().Trim()
                            }.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))
                            DataGridView3.Rows.Add(rdr("Staffid"), fullName, "IN")
                            DataGridView3.ClearSelection()
                            DataGridView3.Rows(0).Selected = True
                        End If
                    End Using
                End Using
            End If

            updatetotals()
            SetEditModeControls(False)
            TextBox4.Clear()
            amountReceived = 0D
            changeAmount = 0D
            Label15.Text = "0.00"
            Button3.Enabled = False
        Finally
            suppressPaymentTextEvents = False
            suppressVehicleSelectionReset = False
        End Try

        CenterWithinPanel1()
        ShowBlurBackdrop()

        Try
            Me.ShowDialog(If(ownerForm IsNot Nothing AndAlso Not ownerForm.IsDisposed, ownerForm, Me.Owner))
        Finally
            CloseBlurBackdrop()
        End Try

        Return completionSucceeded
    End Function

    Public Sub OpenEditServiceForTransaction(ByVal trNumber As String, Optional ByVal ownerForm As Form = Nothing)
        Dim cleanTr As String = If(trNumber, "").Trim()
        If String.IsNullOrWhiteSpace(cleanTr) Then Return

        If ownerForm IsNot Nothing AndAlso Not ownerForm.IsDisposed Then
            Me.Owner = ownerForm
        End If

        If Not Me.Visible Then
            Me.Show(ownerForm)
        Else
            Me.BringToFront()
        End If

        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        Dim vid As String = ""
        Dim staffId As String = ""
        Dim slotNum As String = ""
        Dim statusVal As String = ""

        Dim spSql As String = "
            SELECT TOP 1
                ISNULL(CAST(VID AS VARCHAR(50)), '') AS VID,
                ISNULL(CAST(Staffid AS VARCHAR(50)), '') AS StaffId,
                ISNULL(SlotNumber, '') AS SlotNumber,
                ISNULL(Status, '') AS Status
            FROM Service_progress
            WHERE TRNumber = @TRNumber
              AND Status IN ('On Progress', 'On going', 'On Queue', 'Waiting');"

        Using cmdSp As New SqlCommand(spSql, sqlconn)
            cmdSp.Parameters.AddWithValue("@TRNumber", cleanTr)
            Using rdr As SqlDataReader = cmdSp.ExecuteReader()
                If rdr.Read() Then
                    vid = rdr("VID").ToString().Trim()
                    staffId = rdr("StaffId").ToString().Trim()
                    slotNum = rdr("SlotNumber").ToString().Trim()
                    statusVal = rdr("Status").ToString().Trim()
                End If
            End Using
        End Using

        If String.IsNullOrWhiteSpace(vid) Then
            MsgBox("No active service record found.", MsgBoxStyle.Exclamation, "Not Found")
            ExitEditServiceMode()
            Me.Close()
            Return
        End If

        Dim cid As String = ""
        Dim paidAmt As Decimal = 0D
        Dim servicesList As New List(Of Tuple(Of String, String, Decimal))()
        Dim isStaged As Boolean = False

        Dim stageSql As String = "
            SELECT TOP 1
                ISNULL(CAST(CID AS VARCHAR(50)), '') AS CID,
                ISNULL(AmountReceived, 0) AS AmountReceived,
                ISNULL(ServicesJson, '') AS ServicesJson
            FROM Staged_Queue_Transactions
            WHERE TRNumber = @TRNumber;"

        Using cmdStage As New SqlCommand(stageSql, sqlconn)
            cmdStage.Parameters.AddWithValue("@TRNumber", cleanTr)
            Using rdr As SqlDataReader = cmdStage.ExecuteReader()
                If rdr.Read() Then
                    isStaged = True
                    cid = rdr("CID").ToString().Trim()
                    paidAmt = Convert.ToDecimal(rdr("AmountReceived"))
                    Dim rawServices As String = rdr("ServicesJson").ToString()
                    For Each pair In rawServices.Split(";"c)
                        If String.IsNullOrWhiteSpace(pair) Then Continue For
                        Dim parts = pair.Split("|"c)
                        If parts.Length >= 2 Then
                            Dim svcCode As String = parts(0).Trim()
                            Dim svcPrice As Decimal
                            If Decimal.TryParse(parts(1), NumberStyles.Any, CultureInfo.InvariantCulture, svcPrice) AndAlso
                               Not String.IsNullOrWhiteSpace(svcCode) Then
                                servicesList.Add(Tuple.Create(svcCode, svcCode, svcPrice))
                            End If
                        End If
                    Next
                End If
            End Using
        End Using

        If Not isStaged Then
            Dim trSql As String = "
                SELECT TOP 1
                    ISNULL(CAST(CID AS VARCHAR(50)), '') AS CID,
                    ISNULL(AmountReceived, 0) AS AmountReceived
                FROM Transaction_tbl
                WHERE TransactionNumber = @TRNumber;"

            Using cmdTr As New SqlCommand(trSql, sqlconn)
                cmdTr.Parameters.AddWithValue("@TRNumber", cleanTr)
                Using rdr As SqlDataReader = cmdTr.ExecuteReader()
                    If rdr.Read() Then
                        cid = rdr("CID").ToString().Trim()
                        paidAmt = Convert.ToDecimal(rdr("AmountReceived"))
                    End If
                End Using
            End Using

            Dim recSql As String = "
                SELECT TR.SVC, ISNULL(TR.Price, 0) AS Price
                FROM Transaction_receipt AS TR
                WHERE TR.TransactionNumber = @TRNumber;"

            Using cmdRec As New SqlCommand(recSql, sqlconn)
                cmdRec.Parameters.AddWithValue("@TRNumber", cleanTr)
                Using rdr As SqlDataReader = cmdRec.ExecuteReader()
                    While rdr.Read()
                        Dim svcCode As String = rdr("SVC").ToString().Trim()
                        Dim svcPrice As Decimal = Convert.ToDecimal(rdr("Price"))
                        servicesList.Add(Tuple.Create(svcCode, svcCode, svcPrice))
                    End While
                End Using
            End Using
        End If

        Dim resolvedServices As New List(Of Tuple(Of String, String, Decimal))()
        For Each item In servicesList
            Dim svcName As String = ResolveServiceDisplayName(item.Item1)
            resolvedServices.Add(Tuple.Create(item.Item1, svcName, item.Item3))
        Next

        Dim customerName As String = ""
        If Not String.IsNullOrWhiteSpace(cid) Then
            Dim custSql As String = "
                SELECT TOP 1
                    LTRIM(RTRIM(CONCAT(ISNULL(Fname, ''), ' ', ISNULL(Mname, ''), ' ', ISNULL(Lname, ''), ' ', ISNULL(Extension, '')))) AS FullName
                FROM Customer_tbl
                WHERE CID = @CID;"
            Using cmdCust As New SqlCommand(custSql, sqlconn)
                cmdCust.Parameters.AddWithValue("@CID", cid)
                Dim obj = cmdCust.ExecuteScalar()
                If obj IsNot Nothing AndAlso Not IsDBNull(obj) Then
                    customerName = obj.ToString().Trim()
                End If
            End Using
        End If

        editingTrNumber = cleanTr
        editingVid = vid
        editingSlotNumber = slotNum
        editingStaffId = staffId
        editingStatus = statusVal
        initialEditPaymentAmount = paidAmt

        suppressVehicleSelectionReset = True
        suppressPaymentTextEvents = True
        Try
            TextBox1.Text = cleanTr
            TextBox2.Text = cid
            TextBox3.Text = customerName

            DataGridView1.Rows.Clear()
            Dim vehSql As String = "
                SELECT TOP 1 rec, plateNumber, v_type, v_size, v_color, v_model
                FROM vehicle_reg
                WHERE rec = @VID;"
            Using cmdVeh As New SqlCommand(vehSql, sqlconn)
                cmdVeh.Parameters.AddWithValue("@VID", vid)
                Using rdr As SqlDataReader = cmdVeh.ExecuteReader()
                    If rdr.Read() Then
                        DataGridView1.Rows.Add(
                            rdr("rec"),
                            rdr("plateNumber"),
                            rdr("v_type"),
                            rdr("v_size"),
                            rdr("v_color").ToString() & " " & rdr("v_model").ToString()
                        )
                    End If
                End Using
            End Using

            If DataGridView1.Rows.Count > 0 Then
                DataGridView1.ClearSelection()
                DataGridView1.Rows(0).Selected = True
                If DataGridView1.Rows(0).Cells.Count > 1 Then
                    DataGridView1.CurrentCell = DataGridView1.Rows(0).Cells(1)
                End If
            End If

            DataGridView2.Rows.Clear()
            For Each svc In resolvedServices
                DataGridView2.Rows.Add(svc.Item1, svc.Item2, svc.Item3.ToString("N2"), "Remove")
            Next
            EnsureRemoveButtonTextOnGrid2()

            ComboBox1.Items.Clear()
            If Not String.IsNullOrWhiteSpace(slotNum) Then
                ComboBox1.Items.Add(slotNum)
                ComboBox1.SelectedItem = slotNum
            End If

            DataGridView3.Rows.Clear()
            If Not String.IsNullOrWhiteSpace(staffId) AndAlso
               Not String.Equals(staffId, QueueUnassignedStaffId, StringComparison.OrdinalIgnoreCase) Then
                Dim stfSql As String = "
                    SELECT TOP 1 Staffid, Fname, Lname, Extension
                    FROM Staff_Tbl
                    WHERE Staffid = @StaffId;"
                Using cmdStf As New SqlCommand(stfSql, sqlconn)
                    cmdStf.Parameters.AddWithValue("@StaffId", staffId)
                    Using rdr As SqlDataReader = cmdStf.ExecuteReader()
                        If rdr.Read() Then
                            Dim fullName As String = String.Join(" ", {
                                rdr("Fname").ToString().Trim(),
                                rdr("Lname").ToString().Trim(),
                                rdr("Extension").ToString().Trim()
                            }.Where(Function(p) Not String.IsNullOrWhiteSpace(p)))
                            DataGridView3.Rows.Add(rdr("Staffid"), fullName, "IN")
                            DataGridView3.ClearSelection()
                            DataGridView3.Rows(0).Selected = True
                        End If
                    End Using
                End Using
            End If

            updatetotals()
            amountReceived = paidAmt
            TextBox4.Text = paidAmt.ToString("N2")
            SetEditModeControls(True)
            EvaluatePaymentAndButtonState(showInsufficientPrompt:=False, formatOnValid:=False)
        Finally
            suppressPaymentTextEvents = False
            suppressVehicleSelectionReset = False
        End Try

        initialEditServicesSignature = SerializeSelectedServices()

        CenterWithinPanel1()
        ShowBlurBackdrop()
    End Sub

    Private Function ResolveServiceDisplayName(ByVal svcCode As String) As String
        If String.IsNullOrWhiteSpace(svcCode) Then Return ""
        Try
            EnsureConnectionOpen()
            Dim nameCol As String = Nothing
            Dim tblName As String = Nothing

            Using cmdMeta As New SqlCommand("
                SELECT TOP 1 TABLE_NAME, COLUMN_NAME
                FROM INFORMATION_SCHEMA.COLUMNS
                WHERE LOWER(TABLE_NAME) IN ('service_tbl', 'services_tbl')
                  AND LOWER(COLUMN_NAME) IN ('service_name', 'servicename', 'svc_name', 'description', 'service')
                ORDER BY CASE LOWER(COLUMN_NAME)
                    WHEN 'service_name' THEN 1
                    WHEN 'servicename' THEN 2
                    WHEN 'svc_name' THEN 3
                    WHEN 'service' THEN 4
                    ELSE 5
                END;", sqlconn)
                Using rdr As SqlDataReader = cmdMeta.ExecuteReader()
                    If rdr.Read() Then
                        tblName = rdr("TABLE_NAME").ToString()
                        nameCol = rdr("COLUMN_NAME").ToString()
                    End If
                End Using
            End Using

            If Not String.IsNullOrWhiteSpace(tblName) AndAlso Not String.IsNullOrWhiteSpace(nameCol) Then
                Dim idCol As String = Nothing
                Using cmdId As New SqlCommand($"
                    SELECT TOP 1 COLUMN_NAME
                    FROM INFORMATION_SCHEMA.COLUMNS
                    WHERE TABLE_NAME = @Tbl
                      AND LOWER(COLUMN_NAME) IN ('svc_id', 'svcid', 'service_id', 'serviceid', 'svc', 'code', 'id')
                    ORDER BY CASE LOWER(COLUMN_NAME)
                        WHEN 'svc_id' THEN 1
                        WHEN 'svcid' THEN 2
                        WHEN 'service_id' THEN 3
                        WHEN 'serviceid' THEN 4
                        WHEN 'svc' THEN 5
                        WHEN 'code' THEN 6
                        ELSE 7
                    END;", sqlconn)
                    cmdId.Parameters.AddWithValue("@Tbl", tblName)
                    Dim idObj = cmdId.ExecuteScalar()
                    If idObj IsNot Nothing AndAlso Not IsDBNull(idObj) Then
                        idCol = idObj.ToString()
                    End If
                End Using

                If Not String.IsNullOrWhiteSpace(idCol) Then
                    Using cmdName As New SqlCommand($"SELECT TOP 1 [{nameCol}] FROM [{tblName}] WHERE CAST([{idCol}] AS VARCHAR(50)) = @Code;", sqlconn)
                        cmdName.Parameters.AddWithValue("@Code", svcCode)
                        Dim valObj = cmdName.ExecuteScalar()
                        If valObj IsNot Nothing AndAlso Not IsDBNull(valObj) AndAlso Not String.IsNullOrWhiteSpace(valObj.ToString()) Then
                            Return valObj.ToString().Trim()
                        End If
                    End Using
                End If
            End If
        Catch
        End Try
        Return svcCode
    End Function

    Private Sub Transaction_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        EnsureStagedQueueTableExists()
        EnsureSelectPlateButton()
        If Not isEditServiceMode AndAlso Not isPaymentCompletionMode Then
            SetEditModeControls(False)
            readvehicle()
            CreatetransactionNo()
            readavailablestaff()
            readslotavailable()
            TextBox4.Clear()
            EvaluatePaymentAndButtonState(showInsufficientPrompt:=False, formatOnValid:=False)
        End If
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
        If isEditServiceMode Then
            ExitEditServiceMode()
        End If
        If isPaymentCompletionMode Then
            isPaymentCompletionMode = False
            completionTrNumber = ""
            completionVid = ""
            completionSlotNumber = ""
            completionStaffId = ""
            SetEditModeControls(False)
        End If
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
        Dim checkSql As String = "
            SELECT COUNT(*)
            FROM Slot_tbl
            WHERE Status = 'Available'"
        Using cmd As New SqlCommand(checkSql, sqlconn)
            Dim availCount As Integer = Convert.ToInt32(cmd.ExecuteScalar())
            Return availCount > 0
        End Using
    End Function

    Sub readslotavailable()
        If isEditServiceMode OrElse isPaymentCompletionMode Then Return
        EnsureConnectionOpen()

        Dim previousSelection As String = ComboBox1.Text.Trim()
        ComboBox1.Items.Clear()

        str = "SELECT Slot " &
              "FROM Slot_tbl " &
              "WHERE Status = 'Available' " &
              "ORDER BY TRY_CAST(REPLACE(LTRIM(RTRIM(Slot)), 'Slot', '') AS INT), Slot ASC"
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
        If isEditServiceMode OrElse isPaymentCompletionMode Then Return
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
        If isEditServiceMode OrElse isPaymentCompletionMode Then Return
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
        If isEditServiceMode OrElse isPaymentCompletionMode Then Return
        EnsureConnectionOpen()
        suppressVehicleSelectionReset = True
        Try
            DataGridView1.Rows.Clear()

            If String.IsNullOrWhiteSpace(TextBox2.Text) Then
                Return
            End If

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
                cmdVeh.Parameters.AddWithValue("@CID", TextBox2.Text.Trim())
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
        Finally
            suppressVehicleSelectionReset = False
        End Try
    End Sub

    Private Function LoadAvailableVehiclesForPlatePicker(Optional ByVal filterText As String = "") As DataTable
        EnsureConnectionOpen()
        Dim dt As New DataTable()

        Dim sql As String = "
            SELECT V.rec AS VID,
                   V.CID,
                   V.plateNumber,
                   V.v_type,
                   V.v_size,
                   LTRIM(RTRIM(ISNULL(V.v_color, '') + ' ' + ISNULL(V.v_model, ''))) AS Details,
                   LTRIM(RTRIM(ISNULL(C.Fname, '') + ' ' + ISNULL(C.Mname, '') + ' ' + ISNULL(C.Lname, '') + ' ' + ISNULL(C.Extension, ''))) AS CustomerName
            FROM vehicle_reg AS V
            LEFT JOIN Customer_tbl AS C ON C.CID = V.CID
            WHERE NOT EXISTS (
                SELECT 1
                FROM Service_progress AS SP
                WHERE SP.VID = V.rec
                  AND SP.Status IN ('On Progress', 'On going', 'On Queue', 'Waiting')
            )"

        If Not String.IsNullOrWhiteSpace(filterText) Then
            sql &= " AND (V.plateNumber LIKE @Filter OR V.v_model LIKE @Filter OR C.Fname LIKE @Filter OR C.Lname LIKE @Filter)"
        End If

        sql &= " ORDER BY V.plateNumber ASC"

        Using cmd As New SqlCommand(sql, sqlconn)
            If Not String.IsNullOrWhiteSpace(filterText) Then
                cmd.Parameters.AddWithValue("@Filter", "%" & filterText.Trim() & "%")
            End If
            Using da As New SqlDataAdapter(cmd)
                da.Fill(dt)
            End Using
        End Using

        Return dt
    End Function

    Public Sub ApplySelectedPlateRecord(ByVal vid As String, ByVal cid As String, ByVal customerName As String)
        If isEditServiceMode OrElse isPaymentCompletionMode Then Return
        If String.IsNullOrWhiteSpace(cid) Then Return

        suppressVehicleSelectionReset = True
        Try
            TextBox2.Text = cid.Trim()
            If Not String.IsNullOrWhiteSpace(customerName) Then
                TextBox3.Text = customerName.Trim()
            End If
        Finally
            suppressVehicleSelectionReset = False
        End Try

        readvehicle()

        For Each row As DataGridViewRow In DataGridView1.Rows
            If row.IsNewRow Then Continue For
            If String.Equals(If(row.Cells(0).Value, "").ToString().Trim(), vid.Trim(), StringComparison.OrdinalIgnoreCase) Then
                DataGridView1.ClearSelection()
                row.Selected = True
                If row.Cells.Count > 1 Then
                    DataGridView1.CurrentCell = row.Cells(1)
                End If
                Exit For
            End If
        Next

        DataGridView2.Rows.Clear()
        Label10.Text = "0"
        Label12.Text = "0.00"
        Label15.Text = "0.00"
        amountReceived = 0D
        changeAmount = 0D
        Button3.Enabled = False
        SyncBackdropZOrder()
        Me.Activate()
    End Sub

    Private Function CanChangeCustomerOrPlate(ByVal targetActionLabel As String) As Boolean
        If isPaymentCompletionMode Then
            MsgBox($"You cannot change the {targetActionLabel} while completing payment.",
                   MsgBoxStyle.Exclamation,
                   "Complete Payment Mode")
            Return False
        End If

        If isEditServiceMode Then
            MsgBox($"You cannot change the {targetActionLabel} while editing an existing service list.",
                   MsgBoxStyle.Exclamation,
                   "Edit Service Mode")
            Return False
        End If

        If DataGridView2.Rows.Count = 0 Then Return True

        MsgBox($"You cannot change the {targetActionLabel} while services are already selected. Remove selected services first.",
               MsgBoxStyle.Exclamation,
               "Services Selected")
        Return False
    End Function

    Private Sub ShowSelectPlateDialog()
        If isPlateDialogOpen Then Return
        If Not CanChangeCustomerOrPlate("plate number") Then Return
        isPlateDialogOpen = True

        Try
            Using dlg As New Form()
                dlg.Text = "Select Plate Number"
                dlg.Size = New Size(640, 420)
                dlg.StartPosition = FormStartPosition.CenterParent
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog
                dlg.MaximizeBox = False
                dlg.MinimizeBox = False

                Dim lblSearch As New Label With {
                    .Text = "Search Plate / Model / Customer:",
                    .Location = New Point(16, 18),
                    .AutoSize = True
                }

                Dim txtSearch As New TextBox With {
                    .Location = New Point(205, 14),
                    .Size = New Size(290, 24)
                }

                Dim btnClose As New Button With {
                    .Text = "Close",
                    .Location = New Point(510, 13),
                    .Size = New Size(100, 26),
                    .DialogResult = DialogResult.Cancel
                }

                AddHandler btnClose.Click,
                    Sub(s As Object, e As EventArgs)
                        dlg.DialogResult = DialogResult.Cancel
                        dlg.Close()
                    End Sub

                Dim grid As New DataGridView With {
                    .Location = New Point(16, 50),
                    .Size = New Size(594, 315),
                    .ReadOnly = True,
                    .AllowUserToAddRows = False,
                    .AllowUserToDeleteRows = False,
                    .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    .MultiSelect = False,
                    .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    .RowHeadersVisible = False
                }

                Dim colSelect As New DataGridViewButtonColumn With {
                    .Name = "colSelect",
                    .HeaderText = "Action",
                    .Text = "Select",
                    .UseColumnTextForButtonValue = True,
                    .FillWeight = 70
                }

                grid.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "VID", .HeaderText = "VID", .Visible = False})
                grid.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "CID", .HeaderText = "CID", .Visible = False})
                grid.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "PlateNumber", .HeaderText = "Plate Number", .FillWeight = 110})
                grid.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "CustomerName", .HeaderText = "Customer", .FillWeight = 140})
                grid.Columns.Add(New DataGridViewTextBoxColumn With {.Name = "Details", .HeaderText = "Vehicle", .FillWeight = 130})
                grid.Columns.Add(colSelect)

                Dim bindRows As Action(Of String) =
                    Sub(filter As String)
                        grid.Rows.Clear()
                        Dim dt = LoadAvailableVehiclesForPlatePicker(filter)
                        For Each r As DataRow In dt.Rows
                            grid.Rows.Add(
                                r("VID").ToString(),
                                r("CID").ToString(),
                                r("plateNumber").ToString(),
                                r("CustomerName").ToString().Trim(),
                                r("Details").ToString().Trim()
                            )
                        Next
                    End Sub

                Dim pickRow As Action(Of Integer) =
                    Sub(rowIdx As Integer)
                        If rowIdx < 0 OrElse rowIdx >= grid.Rows.Count Then Return
                        Dim picked = grid.Rows(rowIdx)
                        ApplySelectedPlateRecord(
                            picked.Cells("VID").Value.ToString(),
                            picked.Cells("CID").Value.ToString(),
                            picked.Cells("CustomerName").Value.ToString()
                        )
                        dlg.DialogResult = DialogResult.OK
                        dlg.Close()
                    End Sub

                AddHandler txtSearch.TextChanged, Sub() bindRows(txtSearch.Text)
                AddHandler grid.CellContentClick,
                    Sub(s As Object, e As DataGridViewCellEventArgs)
                        If e.RowIndex >= 0 AndAlso e.ColumnIndex = grid.Columns("colSelect").Index Then
                            pickRow(e.RowIndex)
                        End If
                    End Sub
                AddHandler grid.CellDoubleClick,
                    Sub(s As Object, e As DataGridViewCellEventArgs)
                        If e.RowIndex >= 0 Then
                            pickRow(e.RowIndex)
                        End If
                    End Sub

                dlg.Controls.AddRange({lblSearch, txtSearch, btnClose, grid})
                dlg.CancelButton = btnClose
                bindRows("")
                dlg.ShowDialog(Me)
            End Using
        Finally
            isPlateDialogOpen = False
        End Try
    End Sub

    Private Sub SelectPlateButton_Click(sender As Object, e As EventArgs)
        ShowSelectPlateDialog()
    End Sub

    Private Sub ResetTransactionInputs()
        suppressVehicleSelectionReset = True
        suppressPaymentTextEvents = True
        Try
            TextBox2.Clear()
            TextBox3.Clear()
            TextBox4.Clear()
            DataGridView1.Rows.Clear()
            DataGridView2.Rows.Clear()
        Finally
            suppressPaymentTextEvents = False
            suppressVehicleSelectionReset = False
        End Try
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
        SetEditModeControls(False)
        Button3.Enabled = False
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        If Not CanChangeCustomerOrPlate("customer") Then Return
        SelectCustomer.ShowDialog()
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        If isPaymentCompletionMode Then Return
        If Not EnsureVehicleSelectedForServices() Then
            MsgBox("Please select a vehicle first.", MsgBoxStyle.Exclamation, "No Vehicle Selected")
            Return
        End If
        SelectService.ShowDialog(Me)
        EnsureRemoveButtonTextOnGrid2()
        updatetotals()
        EvaluatePaymentAndButtonState(showInsufficientPrompt:=False, formatOnValid:=False)
    End Sub

    Private Sub DataGridView2_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView2.CellContentClick
        If isPaymentCompletionMode Then Return
        If e.ColumnIndex = 3 AndAlso e.RowIndex >= 0 Then
            Dim activeServiceCount As Integer = DataGridView2.Rows.Cast(Of DataGridViewRow)().Count(Function(r) Not r.IsNewRow)
            If activeServiceCount <= 1 Then
                MsgBox("At least 1 service is required. You cannot remove the only service in the list.",
                       MsgBoxStyle.Exclamation,
                       "Minimum Service Required")
                Return
            End If

            Dim confirm = MsgBox("Are you sure you want to remove this service?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Removal")
            If confirm = MsgBoxResult.Yes Then
                DataGridView2.Rows.RemoveAt(e.RowIndex)
                updatetotals()
                EvaluatePaymentAndButtonState(showInsufficientPrompt:=False, formatOnValid:=False)
            End If
        End If
    End Sub

    Private Sub DataGridView2_RowsAdded(sender As Object, e As DataGridViewRowsAddedEventArgs) Handles DataGridView2.RowsAdded
        If suppressVehicleSelectionReset Then Return
        For idx As Integer = e.RowIndex To Math.Min(DataGridView2.Rows.Count - 1, e.RowIndex + e.RowCount - 1)
            EnsureRemoveButtonTextOnGrid2(idx)
        Next
        updatetotals()
        EvaluatePaymentAndButtonState(showInsufficientPrompt:=False, formatOnValid:=False)
    End Sub

    Private Sub DataGridView2_RowsRemoved(sender As Object, e As DataGridViewRowsRemovedEventArgs) Handles DataGridView2.RowsRemoved
        If suppressVehicleSelectionReset Then Return
        updatetotals()
        EvaluatePaymentAndButtonState(showInsufficientPrompt:=False, formatOnValid:=False)
    End Sub

    Sub updatetotals()
        Label10.Text = DataGridView2.Rows.Cast(Of DataGridViewRow)().Count(Function(r) Not r.IsNewRow).ToString()
        tprice = 0D
        currenttotal = 0D
        For Each x As DataGridViewRow In DataGridView2.Rows
            If x.IsNewRow Then Continue For
            currenttotal += Convert.ToDecimal(x.Cells(2).Value)
        Next
        Label12.Text = currenttotal.ToString("N2")
    End Sub

    Private Sub DataGridView1_SelectionChanged(sender As Object, e As EventArgs) Handles DataGridView1.SelectionChanged
        If suppressVehicleSelectionReset OrElse isEditServiceMode OrElse isPaymentCompletionMode Then Return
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
        If isEditServiceMode Then
            ExitEditServiceMode()
        End If
        If isPaymentCompletionMode Then
            completionSucceeded = False
            ExitPaymentCompletionMode()
        End If
        CloseBlurBackdrop()
        ResetTransactionInputs()
        Me.Close()
    End Sub

    Private Sub TextBox4_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox4.KeyPress
        If Not isPaymentCompletionMode Then
            e.Handled = True
            Return
        End If

        If Char.IsControl(e.KeyChar) Then Return

        If Char.IsDigit(e.KeyChar) Then Return

        If e.KeyChar = "."c AndAlso Not TextBox4.Text.Contains("."c) Then
            Return
        End If

        e.Handled = True
    End Sub

    Private Sub TextBox4_TextChanged(sender As Object, e As EventArgs) Handles TextBox4.TextChanged
        If suppressPaymentTextEvents Then Return
        If Not isPaymentCompletionMode Then Return

        Dim oldText As String = TextBox4.Text
        Dim oldSelStart As Integer = Math.Max(0, Math.Min(TextBox4.SelectionStart, oldText.Length))
        Dim digitsAndDotsBeforeCaret As Integer = SanitizePaymentInput(oldText.Substring(0, oldSelStart)).Length

        Dim formatted As String = FormatPaymentWhileTyping(oldText)
        If Not String.Equals(oldText, formatted, StringComparison.Ordinal) Then
            suppressPaymentTextEvents = True
            Try
                TextBox4.Text = formatted

                Dim newPos As Integer = 0
                Dim matchedChars As Integer = 0
                While newPos < formatted.Length AndAlso matchedChars < digitsAndDotsBeforeCaret
                    Dim c As Char = formatted(newPos)
                    If Char.IsDigit(c) OrElse c = "."c Then
                        matchedChars += 1
                    End If
                    newPos += 1
                End While
                TextBox4.SelectionStart = Math.Max(0, Math.Min(newPos, formatted.Length))
            Finally
                suppressPaymentTextEvents = False
            End Try
        End If

        EvaluatePaymentAndButtonState(showInsufficientPrompt:=False, formatOnValid:=False)
    End Sub

    Private Sub TextBox4_Validated(sender As Object, e As EventArgs) Handles TextBox4.Validated
        If Not isPaymentCompletionMode Then Return
        EvaluatePaymentAndButtonState(showInsufficientPrompt:=True, formatOnValid:=True)
    End Sub

    Sub computecommision()
        netincome = currenttotal * 0.7D
        commission = currenttotal * 0.3D
    End Sub

    Private Sub NotifyConnectedFormsAfterSave(ByVal trNumber As String, Optional ByVal markQueuedAsKnown As Boolean = False)
        For Each frm As Form In Application.OpenForms
            If frm Is Nothing OrElse frm.IsDisposed Then Continue For
            If TypeOf frm Is Dashboard Then
                Dim dash = DirectCast(frm, Dashboard)
                dash.MarkWaitingTransactionAsNotified(trNumber)
                If markQueuedAsKnown Then
                    dash.MarkQueueTransactionAsKnown(trNumber)
                End If
                dash.loadslots()
            End If
        Next
    End Sub

    Private Function SerializeSelectedServices() As String
        Dim svcLines As New List(Of String)()
        For Each x As DataGridViewRow In DataGridView2.Rows
            If x.IsNewRow Then Continue For
            Dim svcCode As String = If(x.Cells(0).Value, "").ToString().Trim().Replace("|", "").Replace(";", "")
            Dim svcPrice As Decimal = Convert.ToDecimal(x.Cells(2).Value)
            svcLines.Add($"{svcCode}|{svcPrice.ToString(CultureInfo.InvariantCulture)}")
        Next
        Return String.Join(";", svcLines)
    End Function

    Private Sub CompletePostServicePayment()
        Dim totalServiceCount As Integer = DataGridView2.Rows.Cast(Of DataGridViewRow)().Count(Function(r) Not r.IsNewRow)
        If totalServiceCount <= 0 OrElse currenttotal <= 0D Then
            Button3.Enabled = False
            MsgBox("No valid service total found for this transaction.", MsgBoxStyle.Exclamation, "Invalid Total")
            Return
        End If

        Dim cleanPayText As String = SanitizePaymentInput(TextBox4.Text)
        Dim parsedPay As Decimal = 0D
        If Not Decimal.TryParse(cleanPayText, NumberStyles.Any, CultureInfo.InvariantCulture, parsedPay) Then
            parsedPay = 0D
        End If

        If parsedPay < currenttotal Then
            Button3.Enabled = False
            MsgBox(parsedPay.ToString("N2") & " is not enough to pay the total amount of " & currenttotal.ToString("N2"),
                   MsgBoxStyle.Exclamation,
                   "Insufficient Payment")
            TextBox4.Focus()
            Return
        End If

        amountReceived = parsedPay
        changeAmount = Math.Max(0D, parsedPay - currenttotal)
        pymnt = amountReceived.ToString("N2")
        Label15.Text = changeAmount.ToString("N2")
        computecommision()

        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        Dim targetTr As String = completionTrNumber.Trim()
        Dim serializedServices As String = SerializeSelectedServices()

        Dim upsertStageSql As String = "
            IF EXISTS (SELECT 1 FROM Staged_Queue_Transactions WHERE TRNumber = @TRNumber)
                UPDATE Staged_Queue_Transactions
                SET TotalService = @TotalService,
                    TotalAmount = @TotalAmount,
                    AmountReceived = @AmountReceived,
                    ChangeAmount = @ChangeAmount,
                    NetAmount = @NetAmount,
                    UserStamp = @UserStamp,
                    ServicesJson = CASE WHEN @ServicesJson <> '' THEN @ServicesJson ELSE ServicesJson END
                WHERE TRNumber = @TRNumber;
            ELSE
                INSERT INTO Staged_Queue_Transactions
                    (TRNumber, VID, CID, TotalService, TotalAmount, AmountReceived, ChangeAmount, NetAmount, UserStamp, ServicesJson)
                VALUES
                    (@TRNumber, @VID, @CID, @TotalService, @TotalAmount, @AmountReceived, @ChangeAmount, @NetAmount, @UserStamp, @ServicesJson);"

        Using cmdUpdStage As New SqlCommand(upsertStageSql, sqlconn)
            cmdUpdStage.Parameters.AddWithValue("@TRNumber", targetTr)
            cmdUpdStage.Parameters.AddWithValue("@VID", completionVid)
            cmdUpdStage.Parameters.AddWithValue("@CID", TextBox2.Text.Trim())
            cmdUpdStage.Parameters.AddWithValue("@TotalService", totalServiceCount)
            cmdUpdStage.Parameters.AddWithValue("@TotalAmount", currenttotal)
            cmdUpdStage.Parameters.AddWithValue("@AmountReceived", amountReceived)
            cmdUpdStage.Parameters.AddWithValue("@ChangeAmount", changeAmount)
            cmdUpdStage.Parameters.AddWithValue("@NetAmount", netincome)
            cmdUpdStage.Parameters.AddWithValue("@UserStamp", If(Fname, ""))
            cmdUpdStage.Parameters.AddWithValue("@ServicesJson", serializedServices)
            cmdUpdStage.ExecuteNonQuery()
        End Using

        completionSucceeded = True
        isPaymentCompletionMode = False
        SetEditModeControls(False)
        CloseBlurBackdrop()
        Me.Close()
    End Sub

    Private Sub SaveUpdatedTransactionInPlace()
        Dim totalServiceCount As Integer = DataGridView2.Rows.Cast(Of DataGridViewRow)().Count(Function(r) Not r.IsNewRow)
        If totalServiceCount <= 0 OrElse currenttotal <= 0D Then
            Button3.Enabled = False
            MsgBox("At least 1 service is required before updating.", MsgBoxStyle.Exclamation, "No Service Selected")
            Return
        End If

        Dim serializedServices As String = SerializeSelectedServices()
        If String.Equals(serializedServices, initialEditServicesSignature, StringComparison.Ordinal) Then
            MsgBox("No changes made", MsgBoxStyle.Information, "No Changes")
            ExitEditServiceMode()
            ResetTransactionInputs()
            CloseBlurBackdrop()
            Me.Close()
            Return
        End If

        ' Preserve existing payment state (0.00 when deferred until service completion)
        amountReceived = initialEditPaymentAmount
        changeAmount = Math.Max(0D, amountReceived - currenttotal)
        Label15.Text = changeAmount.ToString("N2")
        computecommision()

        Dim targetTr As String = editingTrNumber.Trim()

        EnsureConnectionOpen()
        EnsureStagedQueueTableExists()

        Dim isStagedRow As Boolean = False
        Using cmdCheck As New SqlCommand("SELECT COUNT(*) FROM Staged_Queue_Transactions WHERE TRNumber = @TRNumber;", sqlconn)
            cmdCheck.Parameters.AddWithValue("@TRNumber", targetTr)
            isStagedRow = (Convert.ToInt32(cmdCheck.ExecuteScalar()) > 0)
        End Using

        Using sqlTran As SqlTransaction = sqlconn.BeginTransaction()
            Try
                If isStagedRow Then
                    Dim updStageSql As String = "
                        UPDATE Staged_Queue_Transactions
                        SET TotalService = @TotalService,
                            TotalAmount = @TotalAmount,
                            AmountReceived = @AmountReceived,
                            ChangeAmount = @ChangeAmount,
                            NetAmount = @NetAmount,
                            UserStamp = @UserStamp,
                            ServicesJson = @ServicesJson
                        WHERE TRNumber = @TRNumber;"

                    Using cmdStage As New SqlCommand(updStageSql, sqlconn, sqlTran)
                        cmdStage.Parameters.AddWithValue("@TotalService", totalServiceCount)
                        cmdStage.Parameters.AddWithValue("@TotalAmount", currenttotal)
                        cmdStage.Parameters.AddWithValue("@AmountReceived", amountReceived)
                        cmdStage.Parameters.AddWithValue("@ChangeAmount", changeAmount)
                        cmdStage.Parameters.AddWithValue("@NetAmount", netincome)
                        cmdStage.Parameters.AddWithValue("@UserStamp", If(Fname, ""))
                        cmdStage.Parameters.AddWithValue("@ServicesJson", serializedServices)
                        cmdStage.Parameters.AddWithValue("@TRNumber", targetTr)
                        cmdStage.ExecuteNonQuery()
                    End Using
                Else
                    Dim updTrSql As String = "
                        UPDATE Transaction_tbl
                        SET TotalService = @TotalService,
                            TotalAmount = @TotalAmount,
                            AmountReceived = @AmountReceived,
                            Change = @Change,
                            NetAmount = @NetAmount,
                            UserStamp = @UserStamp
                        WHERE TransactionNumber = @TransactionNumber;"

                    Using cmdTr As New SqlCommand(updTrSql, sqlconn, sqlTran)
                        cmdTr.Parameters.AddWithValue("@TotalService", totalServiceCount)
                        cmdTr.Parameters.AddWithValue("@TotalAmount", currenttotal)
                        cmdTr.Parameters.AddWithValue("@AmountReceived", amountReceived)
                        cmdTr.Parameters.AddWithValue("@Change", changeAmount)
                        cmdTr.Parameters.AddWithValue("@NetAmount", netincome)
                        cmdTr.Parameters.AddWithValue("@UserStamp", If(Fname, ""))
                        cmdTr.Parameters.AddWithValue("@TransactionNumber", targetTr)
                        cmdTr.ExecuteNonQuery()
                    End Using

                    Using cmdDelRec As New SqlCommand("DELETE FROM Transaction_receipt WHERE TransactionNumber = @TransactionNumber;", sqlconn, sqlTran)
                        cmdDelRec.Parameters.AddWithValue("@TransactionNumber", targetTr)
                        cmdDelRec.ExecuteNonQuery()
                    End Using

                    For Each x As DataGridViewRow In DataGridView2.Rows
                        If x.IsNewRow Then Continue For
                        Dim svcCode As String = x.Cells(0).Value.ToString().Trim()
                        Dim svcPrice As Decimal = Convert.ToDecimal(x.Cells(2).Value)
                        Using cmdInsRec As New SqlCommand("INSERT INTO Transaction_receipt (TransactionNumber, SVC, Price) VALUES (@TransactionNumber, @SVC, @Price);", sqlconn, sqlTran)
                            cmdInsRec.Parameters.AddWithValue("@TransactionNumber", targetTr)
                            cmdInsRec.Parameters.AddWithValue("@SVC", svcCode)
                            cmdInsRec.Parameters.AddWithValue("@Price", svcPrice)
                            cmdInsRec.ExecuteNonQuery()
                        End Using
                    Next

                    Dim updCommSql As String = "
                        UPDATE Commission_tbl
                        SET commission = @Commission
                        WHERE TransactionNumber = @TransactionNumber
                          AND status = 'Pending';"

                    Using cmdComm As New SqlCommand(updCommSql, sqlconn, sqlTran)
                        cmdComm.Parameters.AddWithValue("@Commission", commission)
                        cmdComm.Parameters.AddWithValue("@TransactionNumber", targetTr)
                        cmdComm.ExecuteNonQuery()
                    End Using
                End If

                sqlTran.Commit()
            Catch
                sqlTran.Rollback()
                Throw
            End Try
        End Using

        ExitEditServiceMode()
        ResetTransactionInputs()
        CloseBlurBackdrop()
        Me.Close()

        NotifyConnectedFormsAfterSave(targetTr)

        MessageBox.Show(
            "Services have been updated.",
            "Services Updated",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information)
    End Sub

    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        If isPaymentCompletionMode Then
            Try
                CompletePostServicePayment()
            Catch ex As Exception
                MessageBox.Show("Error completing payment: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
            Return
        End If

        If isEditServiceMode Then
            Try
                SaveUpdatedTransactionInPlace()
            Catch ex As Exception
                MessageBox.Show("Error updating services: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
            Return
        End If

        If DataGridView1.CurrentRow Is Nothing Then
            MsgBox("Please select a vehicle first.", MsgBoxStyle.Exclamation, "No Vehicle Selected")
            Return
        End If
        If DataGridView2.Rows.Count = 0 OrElse currenttotal <= 0D Then
            Button3.Enabled = False
            MsgBox("Please select at least one service before proceeding.", MsgBoxStyle.Exclamation, "No Service Selected")
            Return
        End If
        If String.IsNullOrWhiteSpace(ComboBox1.Text) OrElse ComboBox1.SelectedIndex < 0 Then
            MsgBox("Please select a slot or Queue from the list.", MsgBoxStyle.Exclamation, "Slot Required")
            Return
        End If

        Dim chosenSlot As String = ComboBox1.Text.Trim()

        readslotavailable()
        If Not ComboBox1.Items.Contains(chosenSlot) Then
            MsgBox("The selected slot (" & chosenSlot & ") is no longer available. Please choose another slot.", MsgBoxStyle.Exclamation, "Slot Unavailable")
            Return
        End If
        ComboBox1.SelectedItem = chosenSlot

        Dim isQueueSelected As Boolean = (chosenSlot = "Queue")
        Dim hasFreeStaffRows As Boolean = (DataGridView3.Rows.Count > 0)

        If isQueueSelected AndAlso HasAvailableSlots() AndAlso hasFreeStaffRows Then
            MsgBox("Slots and available staff are ready. Please select an available slot and staff member instead of Queue.", MsgBoxStyle.Exclamation, "Slots & Staff Available")
            Return
        End If

        If hasFreeStaffRows AndAlso DataGridView3.SelectedRows.Count = 0 Then
            MsgBox("Please select a staff member.", MsgBoxStyle.Exclamation, "No Staff Selected")
            Return
        End If

        ' Payment is deferred until service finishes; keep payment fields zeroed during initial service entry
        amountReceived = 0D
        changeAmount = 0D
        pymnt = "0.00"
        Label15.Text = "0.00"
        TextBox4.Clear()

        Dim i As Integer = DataGridView1.CurrentRow.Index
        Dim vid As String = DataGridView1.Item(0, i).Value.ToString()
        Dim plateNo As String = If(DataGridView1.Item(1, i).Value, "").ToString().Trim()
        Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(plateNo), "Client", plateNo)
        Dim currentTrNo As String = TextBox1.Text.Trim()
        computecommision()

        Dim startsServiceNow As Boolean = (Not isQueueSelected) AndAlso (DataGridView3.SelectedRows.Count > 0)
        Dim placedInWaitingSlot As Boolean = False
        Dim placedInQueue As Boolean = False

        ' Always stage transaction first; collect payment, commit to SQL, and show receipt when service completes
        Dim primaryStaffId As String = If(DataGridView3.SelectedRows.Count > 0,
                                          DataGridView3.SelectedRows(0).Cells(0).Value.ToString().Trim(),
                                          QueueUnassignedStaffId)
        savestagedtransaction(primaryStaffId, vid)
        For Each frm As Form In Application.OpenForms
            If frm IsNot Nothing AndAlso Not frm.IsDisposed AndAlso TypeOf frm Is Dashboard Then
                DirectCast(frm, Dashboard).RecordTransactionEntryOrder(currentTrNo)
            End If
        Next

        If isQueueSelected Then
            saveprogress(primaryStaffId, "Queue", "On Queue", vid)
            placedInQueue = True
        ElseIf startsServiceNow Then
            For Each r As DataGridViewRow In DataGridView3.SelectedRows
                Dim selectedStaffId As String = r.Cells(0).Value.ToString().Trim()
                saveprogress(selectedStaffId, chosenSlot, "On Progress", vid)
            Next
            updateslot(chosenSlot)
        Else
            saveprogress(primaryStaffId, chosenSlot, "Waiting", vid)
            updateslot(chosenSlot)
            placedInWaitingSlot = True
        End If

        readslotavailable()
        readavailablestaff()

        If startsServiceNow Then
            MessageBox.Show(
                Me,
                $"Vehicle [{plateDisplay}] moved to {chosenSlot}.",
                "Moved to Slot",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
        End If

        ResetTransactionInputs()
        CreatetransactionNo()

        NotifyConnectedFormsAfterSave(currentTrNo, markQueuedAsKnown:=placedInQueue)

        If placedInWaitingSlot Then
            MessageBox.Show(
                Me,
                $"Vehicle [{plateDisplay}] is Waiting for Staff in {chosenSlot}.",
                "Waiting for Staff",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information)
            SyncBackdropZOrder()
            Me.Activate()
        ElseIf placedInQueue Then
            MessageBox.Show(
                Me,
                $"Vehicle [{plateDisplay}] moved to Queue.",
                "Added to Queue",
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
        Dim serializedServices As String = SerializeSelectedServices()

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

    Private Sub Panel1_Paint(sender As Object, e As PaintEventArgs) Handles Panel1.Paint

    End Sub
End Class