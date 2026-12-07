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

    Protected Overrides Sub OnShown(e As EventArgs)
        MyBase.OnShown(e)
        ' Clear initial focus cue on form appearance
        Me.ActiveControl = Nothing
    End Sub

    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, keyData As Keys) As Boolean
        Dim keyCode As Keys = keyData And Keys.KeyCode
        If keyCode = Keys.Up OrElse keyCode = Keys.Down OrElse keyCode = Keys.Left OrElse keyCode = Keys.Right Then
            ' If nothing is focused yet when an arrow key is pressed, focus the first nav button
            If Me.ActiveControl Is Nothing OrElse Not (TypeOf Me.ActiveControl Is Button) Then
                Button7.Focus() ' Replace Button7 with whichever button is "Staff Management" in your Designer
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
        Public Property PlateNumber As String
        Public Property StaffName As String
    End Class

    Private NotInheritable Class StaffChoiceItem
        Public Property StaffId As String
        Public Property DisplayText As String

        Public Overrides Function ToString() As String
            Return DisplayText
        End Function
    End Class

    ' PictureBox round corners
    Private Sub RoundCorners(pb As PictureBox, radius As Integer)
        If pb.Width <= 0 OrElse pb.Height <= 0 Then Return

        Dim path As New GraphicsPath()
        path.StartFigure()
        path.AddArc(0, 0, radius, radius, 180, 90) ' top-left
        path.AddArc(pb.Width - radius, 0, radius, radius, 270, 90) ' top-right
        path.AddArc(pb.Width - radius, pb.Height - radius, radius, radius, 0, 90) ' bottom-right
        path.AddArc(0, pb.Height - radius, radius, radius, 90, 90) ' bottom-left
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

    ' Panel round corners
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

        ' Reset any leftover previous-day active/queued jobs and set all slots to Available on startup
        ResetSlotsForNewDay(onlyPreviousDays:=True)

        InitializeQueueUI()
        loadslots()
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Dim todayNow As Date = Date.Today
        Dts.Text = Date.Now.ToString("MM/dd/yy")
        Daymain.Text = todayNow.DayOfWeek.ToString()

        ' Automatically reset all slots when the day finishes (date rolls past midnight)
        If todayNow > currentBusinessDate Then
            currentBusinessDate = todayNow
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

    ''' <summary>
    ''' Clears active/queued service records from ended days and resets all slots in slot_tbl to Available.
    ''' </summary>
    Private Sub ResetSlotsForNewDay(ByVal onlyPreviousDays As Boolean)
        EnsureConnectionOpen()

        Dim resetSql As String
        If onlyPreviousDays Then
            ' On app startup: clear leftover jobs from prior dates and reset slots if no today job is active
            resetSql = "
                DELETE SP
                FROM Service_progress AS SP
                INNER JOIN Transaction_tbl AS T ON T.TransactionNumber = SP.TRNumber
                WHERE CAST(T.TransactionDate AS date) < CAST(GETDATE() AS date)
                  AND SP.Status IN ('On Progress', 'On going', 'On Queue');

                UPDATE slot_tbl
                SET Status = 'Available'
                WHERE Slot NOT IN (
                    SELECT DISTINCT SlotNumber
                    FROM Service_progress
                    WHERE Status IN ('On Progress', 'On going')
                      AND SlotNumber IS NOT NULL
                      AND SlotNumber <> 'Queue'
                );"
        Else
            ' At midnight rollover while running: clear all active/queued entries from the finished day and reset every slot
            resetSql = "
                DELETE FROM Service_progress
                WHERE Status IN ('On Progress', 'On going', 'On Queue');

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

    ' Staff Logs Button
    Private Sub Button3_Click(sender As Object, e As EventArgs) Handles Button3.Click
        ShowChildFormInPanel(Staff_logs, Start, Staff_register, GenTransaction, GenEmReport, GenComReport, CommissionSumRep, Customer_Manager, ServiceManagement)
    End Sub

    ' Customer Manager Button
    Private Sub Button4_Click(sender As Object, e As EventArgs) Handles Button4.Click
        ShowChildFormInPanel(Customer_Manager, Payment, Start, GenEmReport, GenComReport, CommissionSumRep, Staff_logs, Staff_register, ServiceManagement)
    End Sub

    ' Service Management Button
    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        ShowChildFormInPanel(ServiceManagement, Payment, GenTransaction, Start, GenComReport, CommissionSumRep, Staff_logs, Customer_Manager, Staff_register)
    End Sub

    ' Generate Company Report Button
    Private Sub Button5_Click(sender As Object, e As EventArgs) Handles Button5.Click
        ShowChildFormInPanel(GenComReport, Payment, GenTransaction, Staff_logs, Customer_Manager, Staff_register, GenEmReport, CommissionSumRep, ServiceManagement, Start)
    End Sub

    ' Staff Register Button
    Private Sub Button7_Click(sender As Object, e As EventArgs) Handles Button7.Click
        ShowChildFormInPanel(Staff_register, Payment, GenTransaction, GenEmReport, GenComReport, CommissionSumRep, Staff_logs, Start, Customer_Manager)
    End Sub

    ' Return to Dashboard main view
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

    ' Scan QR Button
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

                For Each child As Control In pnl.Controls
                    If TypeOf child Is System.Windows.Forms.Button Then
                        child.Height = btnHeight
                        child.Width = Math.Max(80, innerWidth)
                        child.Location = New Point(12, pnl.ClientSize.Height - child.Height - 8)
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
                ISNULL(D.plateNumber, '') AS PlateNumber,
                LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS StaffName
            FROM Service_progress AS SP
            LEFT JOIN vehicle_reg AS D ON D.rec = SP.VID
            LEFT JOIN Staff_Tbl AS C ON C.Staffid = SP.Staffid
            WHERE SP.Status = 'On Queue'
            ORDER BY SP.TRNumber ASC;"

        Dim queueCount As Integer = 0
        Using cmdQ As New SqlCommand(qSql, sqlconn)
            Using reader As SqlDataReader = cmdQ.ExecuteReader()
                While reader.Read()
                    queueCount += 1
                    Dim entry As New QueueEntryInfo With {
                        .TRNumber = reader("TRNumber").ToString().Trim(),
                        .VID = reader("VID").ToString().Trim(),
                        .StaffId = reader("Staffid").ToString().Trim(),
                        .PlateNumber = reader("PlateNumber").ToString().Trim(),
                        .StaffName = reader("StaffName").ToString().Trim()
                    }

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

        queueHeader.Text = $"Queue ({queueCount})"
        If allSlotsFull Then
            queueHeader.ForeColor = Color.DarkRed
            queuePanel.BackColor = Color.FromArgb(255, 244, 229)
        Else
            queueHeader.ForeColor = Color.Black
            queuePanel.BackColor = Color.FromArgb(240, 245, 250)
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

    ''' <summary>
    ''' Loads available staff today (latest log 'IN', not Resigned/Resign, and no active/queued job
    ''' in Service_progress) and asks who will be assigned before moving a vehicle to the target slot.
    ''' </summary>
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
                    AND SP.Status IN ('On Progress', 'On going', 'On Queue')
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
            MessageBox.Show("No available staff members right now.", "No Available Staff", MessageBoxButtons.OK, MessageBoxIcon.Exclamation)
            Return Nothing
        End If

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
    End Function

    Private Sub QueueMoveToSlot_Click(sender As Object, e As EventArgs)
        Dim btn As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim entry As QueueEntryInfo = DirectCast(btn.Tag, QueueEntryInfo)

        Dim targetSlot As String = GetFirstAvailableSlot()
        If String.IsNullOrWhiteSpace(targetSlot) Then
            MessageBox.Show("No available slots right now. Complete an active slot job first.", "All Slots Full", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(entry.PlateNumber), "VID " & entry.VID, entry.PlateNumber)

        If IsQueueEntryUnassigned(entry) Then
            Dim chosenStaffId As String = PromptStaffForSlot(plateDisplay, entry.TRNumber, targetSlot)
            If String.IsNullOrWhiteSpace(chosenStaffId) Then Return
            entry.StaffId = chosenStaffId
        Else
            If Not ShowConfirmSlotDialog(plateDisplay, entry.TRNumber, targetSlot) Then Return
        End If

        Try
            AssignSpecificQueueEntryToSlot(entry, targetSlot)
            loadslots()

            If Application.OpenForms().OfType(Of Transaction)().Any() Then
                Transaction.readavailablestaff()
                Transaction.readslotavailable()
            End If

            MessageBox.Show($"{plateDisplay} has been moved to {targetSlot}.", "Assigned to Slot", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            MessageBox.Show("Error moving queued customer to slot: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub AssignSpecificQueueEntryToSlot(ByVal entry As QueueEntryInfo, ByVal slotNumber As String)
        EnsureConnectionOpen()

        Dim sql As String = "
            UPDATE Service_progress
            SET Staffid = @StaffId,
                SlotNumber = @SlotNumber,
                Status = 'On Progress'
            WHERE TRNumber = @TRNumber
              AND VID = @VID
              AND Status = 'On Queue';

            UPDATE Transaction_tbl
            SET StaffId = @StaffId
            WHERE TransactionNumber = @TRNumber
              AND (StaffId = 'QUEUE' OR StaffId IS NULL OR StaffId = '');

            UPDATE slot_tbl
            SET Status = 'Occupied'
            WHERE Slot = @SlotNumber;

            IF NOT EXISTS (SELECT 1 FROM Commission_tbl WHERE TransactionNumber = @TRNumber AND Staffid = @StaffId)
            BEGIN
                INSERT INTO Commission_tbl (TransactionNumber, ServiceDate, Staffid, commission, status)
                SELECT T.TransactionNumber, CAST(GETDATE() AS date), @StaffId,
                       CAST(ISNULL(T.TotalAmount, 0) * 0.30 AS decimal(18,2)), 'Pending'
                FROM Transaction_tbl AS T
                WHERE T.TransactionNumber = @TRNumber;
            END;

            IF @StaffId <> '' AND @StaffId <> 'QUEUE'
            BEGIN
                UPDATE E
                SET T_stat = 'ON SLOT'
                FROM Emp_logs AS E
                WHERE E.staff_id = @StaffId
                  AND E.T_date = CAST(GETDATE() AS date)
                  AND E.Rec = (
                      SELECT TOP 1 Rec
                      FROM Emp_logs
                      WHERE staff_id = @StaffId AND T_date = CAST(GETDATE() AS date)
                      ORDER BY Rec DESC
                  );
            END;"

        Using cmd As New SqlCommand(sql, sqlconn)
            cmd.Parameters.AddWithValue("@SlotNumber", slotNumber)
            cmd.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmd.Parameters.AddWithValue("@VID", entry.VID)
            cmd.Parameters.AddWithValue("@StaffId", entry.StaffId)
            cmd.ExecuteNonQuery()
        End Using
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

        ' 1. Update Service_progress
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

        ' 2. Detect the status column name in Transaction_tbl and update it to 'Cancelled'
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

        ' 3. Update pending Commission_tbl rows (notice lowercase 'status' was already used in your code)
        Dim commSql As String = "
            UPDATE Commission_tbl
            SET status = 'Cancelled'
            WHERE TransactionNumber = @TRNumber AND status = 'Pending';"

        Using cmdComm As New SqlCommand(commSql, sqlconn)
            cmdComm.Parameters.AddWithValue("@TRNumber", entry.TRNumber)
            cmdComm.ExecuteNonQuery()
        End Using

        ' 4. Restore staff log status if assigned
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

    Sub loadslots()
        If sqlconn Is Nothing OrElse String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Connect()
        End If

        Dim slotQuery As String = "
        SELECT
            A.Slot,
            COALESCE(B.Status, A.Status) AS SlotStatus,
            LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS Staff,
            ISNULL(D.plateNumber, '') AS PlateNumber
        FROM slot_tbl AS A WITH (NOLOCK)
        OUTER APPLY (
            SELECT TOP 1 SP.Status, SP.Staffid, SP.VID
            FROM Service_progress AS SP WITH (NOLOCK)
            WHERE SP.SlotNumber = A.Slot
              AND SP.Status IN ('On Progress', 'On going')
            ORDER BY (SELECT NULL)
        ) AS B
        LEFT JOIN Staff_Tbl AS C WITH (NOLOCK)
            ON C.Staffid = B.Staffid
        LEFT JOIN vehicle_reg AS D WITH (NOLOCK)
            ON D.rec = B.VID
        ORDER BY A.Slot ASC;"

        Try
            Dim rows As New List(Of Tuple(Of String, String, String, String))()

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
                            reader("PlateNumber").ToString().Trim()
                        ))
                        End While
                    End Using
                End Using
            End Using

            FlowLayoutPanel1.SuspendLayout()
            FlowLayoutPanel1.Controls.Clear()

            Dim totalSlots As Integer = 0
            Dim availableSlots As Integer = 0

            For Each row In rows
                Dim slotRaw As String = row.Item1
                Dim slotNum As String = slotRaw.Replace("Slot", "").Trim()
                Dim status As String = row.Item2
                Dim staff As String = row.Item3
                Dim plate As String = row.Item4
                Dim isAvailable As Boolean = String.Equals(status, "Available", StringComparison.OrdinalIgnoreCase)
                Dim isJobInProgress As Boolean = Not isAvailable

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
                .Text = status,
                .Font = New Font("Segoe UI", 9, FontStyle.Regular),
                .ForeColor = If(isAvailable, Color.Black, Color.Green),
                .Location = New Point(135, 10),
                .AutoSize = True,
                .Tag = "StatusLabel"
            }

                Dim lblStaff As New Label With {
                .Text = If(isAvailable, "Staff Name", If(String.IsNullOrWhiteSpace(staff), "No Staff", staff)),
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
                pnl.Controls.Add(btnSlot)

                FlowLayoutPanel1.Controls.Add(pnl)
            Next

            FlowLayoutPanel1.ResumeLayout(True)

            allSlotsFull = (totalSlots > 0 AndAlso availableSlots = 0)
            LayoutSlotPanels()
            LoadQueuedCustomers()
            PositionQueuePanelBesideFlow()
        Catch ex As Exception
            If FlowLayoutPanel1 IsNot Nothing Then
                FlowLayoutPanel1.ResumeLayout(True)
            End If
            MessageBox.Show("Error loading slots: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub SlotButton_Click(sender As Object, e As EventArgs)
        Dim clickedButton As System.Windows.Forms.Button = DirectCast(sender, System.Windows.Forms.Button)
        Dim selectedSlot As String = "Slot " & clickedButton.Tag.ToString().Trim()

        Dim confirm = MessageBox.Show("Do you want make this job progress complete?", "Confirm Completion", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
        If confirm = DialogResult.Yes Then
            Try
                restorestafflog(selectedSlot)
                deleteonprogress(selectedSlot)
                updateslot(selectedSlot)

                Dim nextEntry As QueueEntryInfo = GetNextQueuedEntry()
                If nextEntry IsNot Nothing Then
                    Dim plateDisplay As String = If(String.IsNullOrWhiteSpace(nextEntry.PlateNumber), "VID " & nextEntry.VID, nextEntry.PlateNumber)

                    If IsQueueEntryUnassigned(nextEntry) Then
                        Dim chosenStaffId As String = PromptStaffForSlot(plateDisplay, nextEntry.TRNumber, selectedSlot)
                        If Not String.IsNullOrWhiteSpace(chosenStaffId) Then
                            nextEntry.StaffId = chosenStaffId
                            AssignSpecificQueueEntryToSlot(nextEntry, selectedSlot)
                        End If
                    Else
                        If ShowConfirmSlotDialog(plateDisplay, nextEntry.TRNumber, selectedSlot) Then
                            AssignSpecificQueueEntryToSlot(nextEntry, selectedSlot)
                        End If
                    End If
                End If

                loadslots()

                If Application.OpenForms().OfType(Of Transaction)().Any() Then
                    Transaction.readavailablestaff()
                    Transaction.readslotavailable()
                End If

                MessageBox.Show("Slots Have been update", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show("Error completing slot job: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End If
    End Sub

    Private Function GetNextQueuedEntry() As QueueEntryInfo
        EnsureConnectionOpen()

        Dim sql As String = "
            SELECT TOP 1
                SP.TRNumber,
                SP.VID,
                ISNULL(CAST(SP.Staffid AS VARCHAR(50)), '') AS StaffId,
                ISNULL(D.plateNumber, '') AS PlateNumber,
                LTRIM(RTRIM(CONCAT(C.Fname, ' ', C.Lname, ' ', C.Extension))) AS StaffName
            FROM Service_progress AS SP
            LEFT JOIN vehicle_reg AS D ON D.rec = SP.VID
            LEFT JOIN Staff_Tbl AS C ON C.Staffid = SP.Staffid
            WHERE SP.Status = 'On Queue'
            ORDER BY SP.TRNumber ASC;"

        Using cmd As New SqlCommand(sql, sqlconn)
            Using reader As SqlDataReader = cmd.ExecuteReader()
                If reader.Read() Then
                    Return New QueueEntryInfo With {
                        .TRNumber = reader("TRNumber").ToString().Trim(),
                        .VID = reader("VID").ToString().Trim(),
                        .StaffId = reader("Staffid").ToString().Trim(),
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
                WHERE SlotNumber = @SlotNumber AND Status IN ('On Progress', 'On going')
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

    Private Sub Panel1_Paint(sender As Object, e As PaintEventArgs) Handles Panel1.Paint

    End Sub

    Private Sub FlowLayoutPanel1_Paint(sender As Object, e As PaintEventArgs) Handles FlowLayoutPanel1.Paint

    End Sub

    ' Generate QR Button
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

    ' Generate Commission Report Button
    Private Sub Button9_Click(sender As Object, e As EventArgs) Handles Button9.Click
        ShowChildFormInPanel(CommissionSumRep, Payment, GenTransaction, GenEmReport, GenComReport, Staff_logs, Customer_Manager, Staff_register, ServiceManagement, Start)
    End Sub
End Class