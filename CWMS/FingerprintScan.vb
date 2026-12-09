Imports System.Data.SqlClient
Imports System.Drawing
Imports System.IO
Imports System.Linq
Imports System.Runtime.InteropServices
Imports ZKFPEngXControl

Public Class FingerprintScan
    Private Const MaxSavedFingerprintsPerEmployee As Integer = 1
    Private Const SameFingerScanPresses As Integer = 3

    Public recnumber As String
    Public countfinger As Integer
    Private fingerNote As String = ""
    Private WithEvents AxZKFPEngX1 As ZKFPEngXControl.ZKFPEngX
    Private strTemplate As String = ""
    Private isEngineReady As Boolean = False
    Private isProcessingEnroll As Boolean = False
    Private isEnrollingCycleActive As Boolean = False
    Private lastFrameTick As Integer = 0
    Private btnDone As Button

    Private Function PromptFingerComment(ByVal currentNote As String, ByRef enteredNote As String) As Boolean
        enteredNote = currentNote

        Using dlg As New Form()
            dlg.Text = "Finger Enrollment Note"
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.ClientSize = New Size(380, 185)
            dlg.MinimizeBox = False
            dlg.MaximizeBox = False
            dlg.ShowInTaskbar = False
            dlg.TopMost = Me.TopMost

            Dim lblPrompt As New Label() With {
                .Text = "Only the 10 fingers are available. Select or edit which finger to use:",
                .Location = New Point(16, 14),
                .Size = New Size(348, 34),
                .Font = New Font(Me.Font.FontFamily, 9.5F, FontStyle.Bold)
            }

            Dim cmbComment As New ComboBox() With {
                .Location = New Point(16, 54),
                .Size = New Size(348, 56),
                .DropDownStyle = ComboBoxStyle.DropDown,
                .MaxLength = 200
            }
            cmbComment.Items.AddRange(New Object() {
                "Right Thumb",
                "Right Index Finger",
                "Right Middle Finger",
                "Right Ring Finger",
                "Right Little Finger",
                "Left Thumb",
                "Left Index Finger",
                "Left Middle Finger",
                "Left Ring Finger",
                "Left Little Finger"
            })
            cmbComment.Text = If(String.IsNullOrWhiteSpace(currentNote), "Right Index Finger", currentNote)
            cmbComment.SelectAll()

            Dim btnOk As New Button() With {
                .Text = "Start Scan",
                .DialogResult = DialogResult.OK,
                .Location = New Point(188, 134),
                .Size = New Size(84, 32)
            }

            Dim btnCancel As New Button() With {
                .Text = "Cancel",
                .DialogResult = DialogResult.Cancel,
                .Location = New Point(280, 134),
                .Size = New Size(84, 32)
            }

            dlg.Controls.AddRange(New Control() {lblPrompt, cmbComment, btnOk, btnCancel})
            dlg.AcceptButton = btnOk
            dlg.CancelButton = btnCancel

            If dlg.ShowDialog(Me) = DialogResult.OK Then
                enteredNote = cmbComment.Text.Trim()
                Return True
            End If
        End Using

        Return False
    End Function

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

    Private Sub FingerprintScan_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        EnsureConnectionOpen()
        AutoNumber()
        RefreshEnrollmentUiState()
        Timer1.Interval = 1000
        CenterWithinPanel1()
    End Sub

    Private Sub FingerprintScan_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub FingerprintScan_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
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

    Private Sub InvokeUI(action As Action)
        If Me.IsDisposed OrElse Not Me.IsHandleCreated Then Return
        If Me.InvokeRequired Then
            Me.Invoke(action)
        Else
            action()
        End If
    End Sub

    Private Sub SetDoneButtonVisible(ByVal visible As Boolean)
        If visible Then
            If btnDone Is Nothing Then
                btnDone = New Button() With {
                    .Name = "btnDone",
                    .Text = "Done",
                    .Size = New Size(Button2.Width, Button2.Height),
                    .Location = New Point(Button2.Left, Button2.Top - Button2.Height - 8),
                    .BackColor = Color.SeaGreen,
                    .ForeColor = Color.White,
                    .FlatStyle = FlatStyle.Flat,
                    .Anchor = Button2.Anchor
                }
                AddHandler btnDone.Click, AddressOf BtnDone_Click
                Me.Controls.Add(btnDone)
            End If
            btnDone.Visible = True
            btnDone.BringToFront()
        ElseIf btnDone IsNot Nothing Then
            btnDone.Visible = False
        End If
    End Sub

    Private Sub SetScanButtonEnabled(ByVal enabled As Boolean)
        If Button1 IsNot Nothing Then
            Button1.Enabled = enabled
        End If
    End Sub

    Private Sub RefreshEnrollmentUiState()
        countfingerprint()
        Dim limitReached As Boolean = (countfinger >= MaxSavedFingerprintsPerEmployee)
        SetDoneButtonVisible(limitReached)
        SetScanButtonEnabled(Not limitReached AndAlso Not isEnrollingCycleActive)
    End Sub

    Private Sub BtnDone_Click(sender As Object, e As EventArgs)
        Me.Close()
    End Sub

    Sub countfingerprint()
        Try
            Dim empId As String = Staff_add.Txt_EmpID.Text.Trim()
            If String.IsNullOrWhiteSpace(empId) Then
                countfinger = 0
                Return
            End If

            Dim sql As String = "SELECT COUNT(*) FROM dbo.FingerPirnt_tbl WITH (NOLOCK) WHERE Staff_id = @Staff_id"
            Using connCount As New SqlConnection(sqlconn.ConnectionString)
                connCount.Open()
                Using cmdCount As New SqlCommand(sql, connCount)
                    cmdCount.CommandTimeout = 60
                    cmdCount.Parameters.Add("@Staff_id", SqlDbType.VarChar, 50).Value = empId
                    countfinger = Convert.ToInt32(cmdCount.ExecuteScalar())
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Error counting fingerprints: " & ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Sub CreateNewAutoNumber()
        Try
            Using cmdSp As SqlCommand = CreateCommand("SP_AutoNumber", CommandType.StoredProcedure)
                cmdSp.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "REC"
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
                cmdNum.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "REC"
                Dim result As Object = cmdNum.ExecuteScalar()

                If result Is Nothing OrElse IsDBNull(result) Then
                    CreateNewAutoNumber()
                    Using cmdRetry As SqlCommand = CreateCommand(sql, CommandType.Text)
                        cmdRetry.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "REC"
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

    Private Sub DrawScannerImageToPictureBox()
        If AxZKFPEngX1 Is Nothing OrElse Not isEngineReady Then Return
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
            bmp = Nothing
        Catch
            If bmp IsNot Nothing Then
                bmp.Dispose()
            End If
        End Try
    End Sub

    Private Sub AxZKFPEngX1_OnImageReceived(ByRef AImageValid As Boolean) Handles AxZKFPEngX1.OnImageReceived
        If Not AImageValid OrElse isProcessingEnroll Then Return

        Dim nowTick As Integer = Environment.TickCount
        If (nowTick - lastFrameTick) < 65 Then Return
        lastFrameTick = nowTick

        InvokeUI(Sub()
                     DrawScannerImageToPictureBox()
                 End Sub)
    End Sub

    Private Sub AxZKFPEngX1_OnCapture(ByVal ActionResult As Boolean, ByVal ATemplate As Object) Handles AxZKFPEngX1.OnCapture
        If isProcessingEnroll Then Return

        InvokeUI(Sub()
                     If Not ActionResult Then
                         Label1.Text = "Scanner Status: Poor scan. Lift and press the SAME finger again."
                         Return
                     End If

                     DrawScannerImageToPictureBox()
                     Label1.Text = "Scanner Status: Press the SAME finger again until enrollment finishes..."
                 End Sub)
    End Sub

    Private Sub AxZKFPEngX1_OnEnroll(ByVal ActionResult As Boolean, ByVal ATemplate As Object) Handles AxZKFPEngX1.OnEnroll
        If isProcessingEnroll Then Return
        isProcessingEnroll = True

        InvokeUI(Sub()
                     Try
                         If Not ActionResult Then
                             strTemplate = ""
                             isEnrollingCycleActive = False
                             SetScanButtonEnabled(True)
                             Label1.Text = "Scanner Status: Enrollment failed. Click Scan to try again."
                             MessageBox.Show("Enrollment did not match across all scans. Please use the exact same finger from the first scan to the last.",
                                             "Enrollment Mismatch", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                             Return
                         End If

                         If AxZKFPEngX1 Is Nothing OrElse Not isEngineReady Then
                             isEnrollingCycleActive = False
                             SetScanButtonEnabled(True)
                             Label1.Text = "Scanner Status: Scanner is not initialized."
                             Return
                         End If

                         strTemplate = AxZKFPEngX1.GetTemplateAsString()
                         If String.IsNullOrWhiteSpace(strTemplate) AndAlso ATemplate IsNot Nothing Then
                             strTemplate = ATemplate.ToString()
                         End If

                         If String.IsNullOrWhiteSpace(strTemplate) Then
                             isEnrollingCycleActive = False
                             SetScanButtonEnabled(True)
                             Label1.Text = "Scanner Status: Empty template. Click Scan to try again."
                             Return
                         End If

                         countfingerprint()
                         If countfinger >= MaxSavedFingerprintsPerEmployee Then
                             strTemplate = ""
                             isEnrollingCycleActive = False
                             SetDoneButtonVisible(True)
                             SetScanButtonEnabled(False)
                             Label1.Text = "Scanner Status: Maximum of 1 saved fingerprint reached for this employee."
                             MessageBox.Show("This employee already has 1 saved fingerprint record. Delete the existing record first to enroll a new one.",
                                             "Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                             Return
                         End If

                         Dim existingStaffId As String = ""
                         If IsFingerprintAlreadyRegistered(strTemplate, existingStaffId) Then
                             strTemplate = ""
                             isEnrollingCycleActive = False
                             SetScanButtonEnabled(True)
                             Label1.Text = "Scanner Status: Fingerprint already exists in database. Click Scan to retry."
                             MessageBox.Show("This fingerprint is already registered" &
                                             If(String.IsNullOrWhiteSpace(existingStaffId), ".", " under Staff ID: " & existingStaffId & "."),
                                             "Duplicate Fingerprint", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                             Return
                         End If

                         Me.Text = "Scan Status: Same-Finger Enrollment Verified!"
                         Label1.Text = "Scanner Status: Verified. Saving..."
                         Label2.Text = "1"
                         Timer1.Start()
                     Catch ex As Exception
                         strTemplate = ""
                         isEnrollingCycleActive = False
                         SetScanButtonEnabled(True)
                         MessageBox.Show("Enrollment Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                     Finally
                         isProcessingEnroll = False
                     End Try
                 End Sub)
    End Sub

    Private Function IsFingerprintAlreadyRegistered(ByVal newTemplateStr As String, ByRef matchedStaffId As String) As Boolean
        matchedStaffId = ""
        If AxZKFPEngX1 Is Nothing OrElse String.IsNullOrWhiteSpace(newTemplateStr) Then Return False

        Dim sql As String = "SELECT Staff_id, FPrint FROM dbo.FingerPirnt_tbl WITH (NOLOCK) WHERE FPrint IS NOT NULL"

        Using connCheck As New SqlConnection(sqlconn.ConnectionString)
            connCheck.Open()
            Using cmdCheck As New SqlCommand(sql, connCheck)
                cmdCheck.CommandTimeout = 60
                Using reader As SqlDataReader = cmdCheck.ExecuteReader()
                    Dim regChanged As Boolean = False
                    While reader.Read()
                        Dim storedTemplateStr As String = reader("FPrint").ToString()
                        If String.IsNullOrWhiteSpace(storedTemplateStr) Then Continue While

                        If AxZKFPEngX1.VerFingerFromStr(storedTemplateStr, newTemplateStr, False, regChanged) Then
                            matchedStaffId = reader("Staff_id").ToString()
                            Return True
                        End If
                    End While
                End Using
            End Using
        End Using

        Return False
    End Function

    Private Sub ArmEnrollmentCycle()
        Timer1.Stop()
        If PictureBox1.Image IsNot Nothing Then
            PictureBox1.Image.Dispose()
            PictureBox1.Image = Nothing
        End If

        strTemplate = ""
        If AxZKFPEngX1 Is Nothing OrElse Not isEngineReady Then
            isEnrollingCycleActive = False
            SetScanButtonEnabled(True)
            Label1.Text = "Scanner Status: Scanner not ready."
            Return
        End If

        isEnrollingCycleActive = True
        SetScanButtonEnabled(False)
        AxZKFPEngX1.IsRegister = True
        Try
            AxZKFPEngX1.EnrollCount = SameFingerScanPresses
        Catch
            ' Ignore if EnrollCount is fixed/read-only on this SDK version
        End Try

        AxZKFPEngX1.BeginEnroll()
        Dim noteSuffix As String = If(String.IsNullOrWhiteSpace(fingerNote), "", " [" & fingerNote & "]")
        Label1.Text = "Scanner Status: READY" & noteSuffix & "! Press the same finger " & SameFingerScanPresses & " times."
    End Sub

    Sub scanfingerprint()
        ArmEnrollmentCycle()
    End Sub

    Private Function InitializeOrRestartScanner() As Boolean
        ReleaseScanner()

        AxZKFPEngX1 = New ZKFPEngXControl.ZKFPEngX()
        AxZKFPEngX1.SensorIndex = 0

        If AxZKFPEngX1.InitEngine() = 0 Then
            isEngineReady = True
            Return True
        End If

        ReleaseScanner()
        Return False
    End Function

    Private Sub ReleaseScanner()
        Timer1.Stop()
        isProcessingEnroll = False
        isEnrollingCycleActive = False
        Try
            If AxZKFPEngX1 IsNot Nothing Then
                If isEngineReady Then
                    Try
                        AxZKFPEngX1.EndCapture()
                    Catch
                    End Try
                End If
                Marshal.ReleaseComObject(AxZKFPEngX1)
                AxZKFPEngX1 = Nothing
            End If
        Catch
            ' Ignore cleanup errors on exit
        Finally
            isEngineReady = False
            If Not Me.IsDisposed Then
                RefreshEnrollmentUiState()
            End If
        End Try
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        countfingerprint()
        If countfinger >= MaxSavedFingerprintsPerEmployee Then
            isEnrollingCycleActive = False
            SetDoneButtonVisible(True)
            SetScanButtonEnabled(False)
            MessageBox.Show("This employee already has 1 saved fingerprint record. Delete the existing record first to enroll a new one.",
                            "Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        If isEnrollingCycleActive Then
            MessageBox.Show("Enrollment is already in progress. Press your finger on the scanner or click Cancel.",
                            "Already Scanning", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim chosenNote As String = fingerNote
        If Not PromptFingerComment(fingerNote, chosenNote) Then
            Return
        End If
        fingerNote = chosenNote

        SetScanButtonEnabled(False)
        Try
            If InitializeOrRestartScanner() Then
                Me.Text = "Scanner Status: CONNECTED & LISTENING..."
                ArmEnrollmentCycle()
                Dim noteInfo As String = If(String.IsNullOrWhiteSpace(fingerNote), "", vbCrLf & "Finger Note: " & fingerNote)
                MessageBox.Show("Scanner is active. Press the SAME finger " & SameFingerScanPresses & " times until enrollment completes." & noteInfo,
                                "Scanner Status", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Else
                isEnrollingCycleActive = False
                SetScanButtonEnabled(True)
                MessageBox.Show("Failed to initialize hardware engine. Verify the scanner is plugged in.",
                                "Hardware Link Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End If
        Catch ex As Exception
            isEnrollingCycleActive = False
            SetScanButtonEnabled(True)
            MessageBox.Show("ActiveX Allocation Error: " & ex.Message, "Runtime Link Failure", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub Timer1_Tick(sender As Object, e As EventArgs) Handles Timer1.Tick
        Dim currentCount As Integer = 0
        If Integer.TryParse(Label2.Text, currentCount) Then
            If currentCount <= 0 Then
                Timer1.Stop()

                If String.IsNullOrWhiteSpace(strTemplate) Then
                    MessageBox.Show("No valid fingerprint template was captured.", "Save Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    ArmEnrollmentCycle()
                    Return
                End If

                countfingerprint()
                If countfinger >= MaxSavedFingerprintsPerEmployee Then
                    isEnrollingCycleActive = False
                    SetDoneButtonVisible(True)
                    SetScanButtonEnabled(False)
                    MessageBox.Show("Failed to save fingerprint: maximum of 1 saved fingerprint record reached for this employee.",
                                    "Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Return
                End If

                savefingerprint(recnumber, Staff_add.Txt_EmpID.Text.Trim(), fingerNote)
                MessageBox.Show("Fingerprint saved successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)

                CreateNewAutoNumber()
                AutoNumber()
                countfingerprint()
                Staff_add.readfingerprint()

                isEnrollingCycleActive = False
                SetDoneButtonVisible(True)
                SetScanButtonEnabled(False)
                Label1.Text = "Scanner Status: Enrollment complete (1/1 saved). Click Done."
            Else
                Label2.Text = (currentCount - 1).ToString()
            End If
        Else
            Timer1.Stop()
        End If
    End Sub

    Sub savefingerprint(ByVal recno As String, ByVal empid As String, Optional ByVal note As String = "")
        Dim insertSql As String = "INSERT INTO dbo.FingerPirnt_tbl (RecNo, Staff_id, FPrint, FingerNote) VALUES (@RecNo, @Staff_id, @FPrint, @FingerNote)"
        Using cmdSave As SqlCommand = CreateCommand(insertSql, CommandType.Text)
            cmdSave.Parameters.Add("@RecNo", SqlDbType.VarChar, 50).Value = recno
            cmdSave.Parameters.Add("@Staff_id", SqlDbType.VarChar, 50).Value = empid
            cmdSave.Parameters.Add("@FPrint", SqlDbType.VarChar, -1).Value = strTemplate
            cmdSave.Parameters.Add("@FingerNote", SqlDbType.VarChar, 200).Value = If(String.IsNullOrWhiteSpace(note), CType(DBNull.Value, Object), note)
            cmdSave.ExecuteNonQuery()
        End Using
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        Me.Close()
    End Sub

    Private Sub FingerprintScan_FormClosing(sender As Object, e As FormClosingEventArgs) Handles MyBase.FormClosing
        ReleaseScanner()
    End Sub
End Class