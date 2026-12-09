Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Linq
Imports System.Runtime.InteropServices
Imports ZKFPEngXControl

Public Class ScanFingerPrint
    Private WithEvents AxZKFPEngX1 As ZKFPEngXControl.ZKFPEngX
    Private WithEvents btnExit As System.Windows.Forms.Button
    Private isEngineReady As Boolean = False

    Public recnumber As String
    Private identifiedStaffId As String = ""
    Private identifiedName As String = ""
    Private status As String = "IN"

    ' Tracks whether we are updating an existing IN row (OUT) or inserting a new row (IN)
    Private activeLogRec As String = ""

    Private Function ResolveTargetPanel1() As Control
        If Me.Parent IsNot Nothing AndAlso Not Me.Parent.IsDisposed Then
            Return Me.Parent
        End If

        Dim dashForm As Dashboard = Application.OpenForms().OfType(Of Dashboard)().FirstOrDefault(
            Function(d) d IsNot Nothing AndAlso Not d.IsDisposed AndAlso d.Visible AndAlso d.IsHandleCreated
        )
        If dashForm IsNot Nothing Then
            Dim foundInDash As Control = dashForm.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInDash IsNot Nothing AndAlso Not foundInDash.IsDisposed AndAlso foundInDash.IsHandleCreated Then
                Return foundInDash
            End If
            Return dashForm
        End If

        If Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed AndAlso Me.Owner.IsHandleCreated Then
            Dim foundInOwner As Control = Me.Owner.Controls.Find("Panel1", True).FirstOrDefault()
            If foundInOwner IsNot Nothing AndAlso Not foundInOwner.IsDisposed AndAlso foundInOwner.IsHandleCreated Then
                Return foundInOwner
            End If
            Return Me.Owner
        End If

        Return Nothing
    End Function

    Private Sub CenterWithinPanel1()
        If Me.IsDisposed OrElse Me.WindowState = FormWindowState.Maximized Then Return

        If Me.Parent IsNot Nothing Then
            Me.Location = New Point(
                Math.Max(0, (Me.Parent.ClientSize.Width - Me.Width) \ 2),
                Math.Max(0, (Me.Parent.ClientSize.Height - Me.Height) \ 2)
            )
            Return
        End If

        Me.StartPosition = FormStartPosition.Manual
        Dim p1 As Control = ResolveTargetPanel1()

        If p1 IsNot Nothing AndAlso p1.Visible AndAlso p1.Width > 0 AndAlso p1.Height > 0 Then
            Dim rect As Rectangle = p1.RectangleToScreen(p1.ClientRectangle)
            Dim x As Integer = rect.Left + (rect.Width - Me.Width) \ 2
            Dim y As Integer = rect.Top + (rect.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromRectangle(rect).WorkingArea
            x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - Me.Width))
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - Me.Height))

            Me.Location = New Point(x, y)
        ElseIf Me.Owner IsNot Nothing AndAlso Not Me.Owner.IsDisposed Then
            Dim x As Integer = Me.Owner.Left + (Me.Owner.Width - Me.Width) \ 2
            Dim y As Integer = Me.Owner.Top + (Me.Owner.Height - Me.Height) \ 2

            Dim workArea As Rectangle = Screen.FromControl(Me.Owner).WorkingArea
            x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - Me.Width))
            y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - Me.Height))

            Me.Location = New Point(x, y)
        Else
            Dim workArea As Rectangle = Screen.PrimaryScreen.WorkingArea
            Me.Location = New Point(
                workArea.Left + (workArea.Width - Me.Width) \ 2,
                workArea.Top + (workArea.Height - Me.Height) \ 2
            )
        End If
    End Sub

    Private Sub InitializeExitButton()
        If btnExit IsNot Nothing Then
            PositionExitButton()
            Return
        End If

        btnExit = New System.Windows.Forms.Button With {
            .Name = "btnExit",
            .Text = "✕",
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .Size = New Size(28, 24),
            .BackColor = Color.IndianRed,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .TabStop = False
        }
        btnExit.FlatAppearance.BorderSize = 0

        Me.Controls.Add(btnExit)
        btnExit.BringToFront()
        PositionExitButton()
    End Sub

    Private Sub PositionExitButton()
        If btnExit Is Nothing Then Return

        Dim marginRight As Integer = 10
        Dim topY As Integer = 6
        btnExit.Location = New Point(Math.Max(10, Me.ClientSize.Width - btnExit.Width - marginRight), topY)
        btnExit.BringToFront()
    End Sub

    Private Sub ScanFingerPrint_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
        PositionExitButton()
    End Sub

    Private Sub btnExit_Click(sender As Object, e As EventArgs) Handles btnExit.Click
        Timer1.Stop()
        ReleaseScanner()

        If Application.OpenForms().OfType(Of Dashboard)().Any() Then
            Dashboard.Time.Show()
            Dashboard.Dts.Show()
            Dashboard.loadslots()
        End If

        Me.Close()
    End Sub

    Private Sub ScanFingerPrint_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        InitializeExitButton()
        EnsureConnectionOpen()
        AutoNumber()
        CenterWithinPanel1()

        Label1.Text = "2"
        Timer1.Interval = 1000
        Timer1.Start()
    End Sub

    Private Sub ScanFingerPrint_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
        PositionExitButton()
    End Sub

    Private Sub EnsureConnectionOpen()
        If sqlconn.State = ConnectionState.Closed Then
            sqlconn.Open()
        End If
    End Sub

    Private Function CreateCommand(ByVal sqlText As String, ByVal cmdType As CommandType) As SqlCommand
        EnsureConnectionOpen()
        Dim cmd As New SqlCommand(sqlText, sqlconn)
        cmd.CommandType = cmdType
        cmd.CommandTimeout = 60
        Return cmd
    End Function

    Private Function HasActiveProgress(ByVal staffId As String) As Boolean
        If String.IsNullOrWhiteSpace(staffId) Then Return False

        Dim sql As String = "
            SELECT COUNT(*)
            FROM Service_progress WITH (NOLOCK)
            WHERE Staffid = @Staffid
              AND Status IN ('On Progress', 'On going', 'Waiting');"

        Using cmdCheck As SqlCommand = CreateCommand(sql, CommandType.Text)
            cmdCheck.Parameters.Add("@Staffid", SqlDbType.VarChar, 50).Value = staffId.Trim()
            Dim activeCount As Integer = Convert.ToInt32(cmdCheck.ExecuteScalar())
            Return activeCount > 0
        End Using
    End Function

    Private Sub InvokeUI(action As Action)
        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
        If Me.InvokeRequired Then
            Me.Invoke(action)
        Else
            action()
        End If
    End Sub

    Private Sub ResetFormLayout()
        If PictureBox1.Image IsNot Nothing Then
            PictureBox1.Image.Dispose()
        End If
        PictureBox1.Image = Nothing
        PictureBox1.Refresh()
    End Sub

    Sub CreateNewAutoNumber()
        Try
            Using cmdSp As SqlCommand = CreateCommand("SP_AutoNumber", CommandType.StoredProcedure)
                cmdSp.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "LOG"
                cmdSp.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            MessageBox.Show("AutoNumber procedure error: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Sub AutoNumber()
        Try
            Dim sql As String = "SELECT MAX(NewNumber) FROM Autonumber WITH (NOLOCK) WHERE pfx = @pfx"

            Using cmdNum As SqlCommand = CreateCommand(sql, CommandType.Text)
                cmdNum.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "LOG"
                Dim result As Object = cmdNum.ExecuteScalar()

                If result Is Nothing OrElse IsDBNull(result) Then
                    CreateNewAutoNumber()
                    Using cmdRetry As SqlCommand = CreateCommand(sql, CommandType.Text)
                        cmdRetry.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "LOG"
                        Dim retryResult As Object = cmdRetry.ExecuteScalar()
                        recnumber = If(retryResult IsNot Nothing AndAlso Not IsDBNull(retryResult), retryResult.ToString(), "")
                    End Using
                Else
                    recnumber = result.ToString()
                End If
            End Using
        Catch ex As Exception
            MessageBox.Show("AutoNumber error: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Sub scanfinger()
        Try
            ReleaseScanner()

            AxZKFPEngX1 = New ZKFPEngXControl.ZKFPEngX()
            AxZKFPEngX1.SensorIndex = 0

            If AxZKFPEngX1.InitEngine() = 0 Then
                isEngineReady = True
                AxZKFPEngX1.IsRegister = False
                AxZKFPEngX1.BeginCapture()

                Label1.Text = "ACTIVE"
                Label1.ForeColor = Color.Green
            Else
                MessageBox.Show("Hardware Initialization Link Error. Verify reader connection ports.", "Scanner Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Catch ex As Exception
            MessageBox.Show("ActiveX Module Allocation Fault: " & ex.Message, "Runtime Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub DrawScannerImageToPictureBox()
        If AxZKFPEngX1 Is Nothing Then Return
        If PictureBox1.Width <= 0 OrElse PictureBox1.Height <= 0 Then Return

        Dim bmp As New Bitmap(PictureBox1.Width, PictureBox1.Height)
        Try
            Using memoryGraphics As Graphics = Graphics.FromImage(bmp)
                Dim hdc As IntPtr = memoryGraphics.GetHdc()
                Try
                    If AxZKFPEngX1 Is Nothing Then Return
                    AxZKFPEngX1.PrintImageAt(hdc.ToInt32(), 0, 0, PictureBox1.Width, PictureBox1.Height)
                Finally
                    memoryGraphics.ReleaseHdc(hdc)
                End Try
            End Using

            If PictureBox1.Image IsNot Nothing Then
                PictureBox1.Image.Dispose()
            End If
            PictureBox1.Image = bmp
            PictureBox1.Refresh()
            bmp = Nothing
        Catch
            If bmp IsNot Nothing Then
                bmp.Dispose()
            End If
            Throw
        End Try
    End Sub

    Private Sub AxZKFPEngX1_OnImageReceived(ByRef AImageValid As Boolean) Handles AxZKFPEngX1.OnImageReceived
        If AImageValid Then
            InvokeUI(Sub()
                         Try
                             DrawScannerImageToPictureBox()
                         Catch
                             ' Ignore frame drop
                         End Try
                     End Sub)
        End If
    End Sub

    Private Sub AxZKFPEngX1_OnCapture(ByVal ActionResult As Boolean, ByVal ATemplate As Object) Handles AxZKFPEngX1.OnCapture
        InvokeUI(Sub()
                     Try
                         If Not ActionResult Then
                             MessageBox.Show("Bad scan reading quality. Lift and press your finger flatly against the sensor.", "Scan Quality", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                             Return
                         End If

                         If AxZKFPEngX1 Is Nothing Then
                             MessageBox.Show("Scanner is not initialized.", "Scanner Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                             Return
                         End If

                         Dim liveTemplateStr As String = AxZKFPEngX1.GetTemplateAsString()
                         If String.IsNullOrWhiteSpace(liveTemplateStr) Then
                             MessageBox.Show("Could not read fingerprint template. Please try again.", "Scan Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                             Return
                         End If

                         Dim matchFound As Boolean = False
                         Dim staffStatus As String = ""
                         identifiedStaffId = ""
                         identifiedName = ""

                         ' Include S.Status and remove the Active filter so resigned staff can still be identified
                         Dim matchSql As String = "SELECT F.Staff_id, S.Fname, S.Mname, S.Lname, S.Extension, S.Status, F.FPrint " &
                                            "FROM FingerPirnt_tbl F WITH (NOLOCK) " &
                                            "INNER JOIN Staff_Tbl S WITH (NOLOCK) ON F.Staff_id = S.Staffid"

                         Using cmdMatch As SqlCommand = CreateCommand(matchSql, CommandType.Text)
                             Using reader As SqlDataReader = cmdMatch.ExecuteReader()
                                 Dim regChanged As Boolean = False
                                 While reader.Read()
                                     Dim dbTemplateStr As String = reader("FPrint").ToString()
                                     If String.IsNullOrWhiteSpace(dbTemplateStr) Then Continue While

                                     If AxZKFPEngX1.VerFingerFromStr(dbTemplateStr, liveTemplateStr, False, regChanged) Then
                                         matchFound = True
                                         identifiedStaffId = reader("Staff_id").ToString()
                                         staffStatus = reader("Status").ToString().Trim()
                                         identifiedName = String.Join(" ", {
                                         reader("Fname").ToString().Trim(),
                                         reader("Mname").ToString().Trim(),
                                         reader("Lname").ToString().Trim(),
                                         reader("Extension").ToString().Trim()
                                     }.Where(Function(part) Not String.IsNullOrWhiteSpace(part)))
                                         Exit While
                                     End If
                                 End While
                             End Using
                         End Using

                         If matchFound Then
                             ' Block time logging and warn if the employee is resigned
                             If String.Equals(staffStatus, "Resigned", StringComparison.OrdinalIgnoreCase) OrElse
                            String.Equals(staffStatus, "Resign", StringComparison.OrdinalIgnoreCase) Then
                                 MessageBox.Show("This employee is resigned." & vbCrLf &
                                             "Name: " & identifiedName & vbCrLf &
                                             "Staff ID: " & identifiedStaffId,
                                             "Employee Resigned", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                 Return
                             End If

                             checkstatus()

                             If String.Equals(status, "OUT", StringComparison.OrdinalIgnoreCase) AndAlso
                                HasActiveProgress(identifiedStaffId) Then
                                 MessageBox.Show(
                                     "Cannot time OUT while a service is still in progress." & vbCrLf &
                                     "Name: " & identifiedName & vbCrLf &
                                     " ",
                                     "Time Out Blocked - Service In Progress",
                                     MessageBoxButtons.OK,
                                     MessageBoxIcon.Warning)
                                 Return
                             End If

                             savetimelogs()

                             MessageBox.Show(" " & identifiedName & vbCrLf &
                                         "Status: " & status,
                                         "Verification Successful", MessageBoxButtons.OK, MessageBoxIcon.Information)

                             Dim readall As String = "SELECT L.Rec, L.T_date, L.Timelog, L.T_stat, S.Staffid, S.Fname, S.Mname, S.Lname, S.Extension " &
                                                "FROM Emp_logs AS L WITH (NOLOCK) " &
                                                "INNER JOIN Staff_Tbl AS S WITH (NOLOCK) ON S.Staffid = L.staff_id " &
                                                "WHERE L.T_date = CAST(GETDATE() AS date)"
                             Staff_logs.readLogs(readall)
                         Else
                             MessageBox.Show("No matching fingerprint found. Please try again.", "Verification Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                         End If
                     Catch ex As Exception
                         MessageBox.Show("Fingerprint log error: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                     Finally
                         ResetFormLayout()
                     End Try
                 End Sub)
    End Sub

    Sub checkstatus()
        status = "IN"
        activeLogRec = ""

        Try
            Dim statusSql As String = "SELECT TOP 1 Rec, T_stat FROM Emp_logs WITH (NOLOCK) " &
                                    "WHERE staff_id = @staff_id AND T_date = CAST(GETDATE() AS date) " &
                                    "ORDER BY Rec DESC"

            Using cmdStatus As SqlCommand = CreateCommand(statusSql, CommandType.Text)
                cmdStatus.Parameters.Add("@staff_id", SqlDbType.VarChar, 50).Value = identifiedStaffId
                Using reader As SqlDataReader = cmdStatus.ExecuteReader()
                    If reader.Read() Then
                        Dim lastStat As String = reader("T_stat").ToString().Trim().ToUpper()
                        If lastStat = "IN" Then
                            status = "OUT"
                            activeLogRec = reader("Rec").ToString()
                        Else
                            status = "IN"
                        End If
                    End If
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error checking log status: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Sub savetimelogs()
        Dim nowStamp As DateTime = DateTime.Now

        If String.IsNullOrWhiteSpace(recnumber) Then
            AutoNumber()
        End If

        Dim insertSql As String = "INSERT INTO Emp_logs (Rec, staff_id, T_date, Timelog, T_stat) " &
                                "VALUES (@Rec, @staff_id, @T_date, @Timelog, @T_stat)"

        Using cmdLog As SqlCommand = CreateCommand(insertSql, CommandType.Text)
            cmdLog.Parameters.Add("@Rec", SqlDbType.VarChar, 50).Value = recnumber
            cmdLog.Parameters.Add("@staff_id", SqlDbType.VarChar, 50).Value = identifiedStaffId
            cmdLog.Parameters.Add("@T_date", SqlDbType.Date).Value = nowStamp.Date
            cmdLog.Parameters.Add("@Timelog", SqlDbType.VarChar, 20).Value = nowStamp.ToString("HH:mm:ss")
            cmdLog.Parameters.Add("@T_stat", SqlDbType.VarChar, 10).Value = status
            cmdLog.ExecuteNonQuery()
        End Using

        CreateNewAutoNumber()
        AutoNumber()
    End Sub

    Private Sub ReleaseScanner()
        Try
            If AxZKFPEngX1 IsNot Nothing Then
                If isEngineReady Then
                    AxZKFPEngX1.EndCapture()
                End If
                Marshal.ReleaseComObject(AxZKFPEngX1)
                AxZKFPEngX1 = Nothing
            End If
        Catch
            ' Ignore cleanup errors
        Finally
            isEngineReady = False
        End Try
    End Sub

    Private Sub ScanFingerPrint_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        Timer1.Stop()
        ReleaseScanner()
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Dim currentCount As Integer = 0
        If Integer.TryParse(Label1.Text, currentCount) Then
            If currentCount <= 1 Then
                Timer1.Stop()
                scanfinger()
            Else
                Label1.Text = (currentCount - 1).ToString()
            End If
        End If
    End Sub

    Private Sub PictureBox1_Click(sender As Object, e As EventArgs) Handles PictureBox1.Click

    End Sub
End Class