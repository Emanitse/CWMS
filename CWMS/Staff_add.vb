Imports System.Data.SqlClient
Imports System.IO
Imports System.Linq

Public Class Staff_add
    Private isEditMode As Boolean = False
    Private isFormattingText As Boolean = False

    ' Minimum and Maximum character limits for registration fields
    Private Const MinEmpIdLength As Integer = 4
    Private Const MaxEmpIdLength As Integer = 20

    Private Const MinFirstNameLength As Integer = 2
    Private Const MaxFirstNameLength As Integer = 50

    Private Const MinMiddleNameLength As Integer = 1
    Private Const MaxMiddleNameLength As Integer = 50

    Private Const MinLastNameLength As Integer = 2
    Private Const MaxLastNameLength As Integer = 50

    Private Const MinAddressLength As Integer = 8
    Private Const MaxAddressLength As Integer = 255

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

    Private Sub ConfigureTextBoxLimits()
        Txt_EmpID.MaxLength = MaxEmpIdLength
        txt_fname.MaxLength = MaxFirstNameLength
        txt_mname.MaxLength = MaxMiddleNameLength
        txt_lname.MaxLength = MaxLastNameLength
        txt_address.MaxLength = MaxAddressLength
    End Sub

    Private Function CapitalizeWords(ByVal input As String) As String
        If String.IsNullOrEmpty(input) Then Return input

        Dim result As New System.Text.StringBuilder(input.Length)
        Dim capitalizeNext As Boolean = True

        For Each ch As Char In input
            If Char.IsLetter(ch) Then
                If capitalizeNext Then
                    result.Append(Char.ToUpper(ch))
                    capitalizeNext = False
                Else
                    result.Append(ch)
                End If
            Else
                result.Append(ch)
                If ch = " "c OrElse ch = "-"c OrElse ch = "/"c OrElse ch = "."c Then
                    capitalizeNext = True
                End If
            End If
        Next

        Return result.ToString()
    End Function

    Private Function IsAllowedCharForField(ByVal ch As Char, ByVal mode As String) As Boolean
        If Char.IsControl(ch) Then Return True

        Select Case mode
            Case "EmpID"
                Return Char.IsLetterOrDigit(ch) OrElse ch = "-"c OrElse ch = "_"c
            Case "Name"
                Return Char.IsLetter(ch) OrElse ch = " "c OrElse ch = "-"c OrElse ch = "'"c
            Case "LastName"
                Return Char.IsLetter(ch) OrElse ch = " "c OrElse ch = "-"c OrElse ch = "'"c OrElse ch = "."c
            Case "Address"
                Return Char.IsLetterOrDigit(ch) OrElse ch = " "c OrElse ch = "#"c OrElse ch = "."c OrElse ch = "-"c OrElse ch = "/"c OrElse ch = ","c
            Case Else
                Return True
        End Select
    End Function

    Private Sub HandleRestrictedKeyPress(ByVal e As KeyPressEventArgs, ByVal mode As String)
        If Not IsAllowedCharForField(e.KeyChar, mode) Then
            e.Handled = True
        End If
    End Sub

    Private Sub SanitizeAndFormatTextBox(ByVal tb As TextBox, ByVal mode As String, ByVal capitalizeFirstLetters As Boolean, Optional ByVal maxLength As Integer = Integer.MaxValue)
        If isFormattingText OrElse tb Is Nothing Then Return

        Dim original As String = tb.Text
        Dim filtered As New System.Text.StringBuilder(original.Length)

        For Each ch As Char In original
            If IsAllowedCharForField(ch, mode) Then
                filtered.Append(ch)
            End If
        Next

        Dim cleaned As String = filtered.ToString()
        If capitalizeFirstLetters Then
            cleaned = CapitalizeWords(cleaned)
        End If

        If maxLength > 0 AndAlso cleaned.Length > maxLength Then
            cleaned = cleaned.Substring(0, maxLength)
        End If

        If cleaned <> original Then
            isFormattingText = True
            Try
                Dim selStart As Integer = tb.SelectionStart
                tb.Text = cleaned
                tb.SelectionStart = Math.Max(0, Math.Min(selStart, tb.Text.Length))
            Finally
                isFormattingText = False
            End Try
        End If
    End Sub

    Private Sub Txt_EmpID_KeyPress(sender As Object, e As KeyPressEventArgs) Handles Txt_EmpID.KeyPress
        HandleRestrictedKeyPress(e, "EmpID")
    End Sub

    Private Sub Txt_EmpID_TextChanged(sender As Object, e As EventArgs) Handles Txt_EmpID.TextChanged
        SanitizeAndFormatTextBox(Txt_EmpID, "EmpID", False, MaxEmpIdLength)
    End Sub

    Private Sub txt_fname_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txt_fname.KeyPress
        HandleRestrictedKeyPress(e, "Name")
    End Sub

    Private Sub txt_fname_TextChanged(sender As Object, e As EventArgs) Handles txt_fname.TextChanged
        SanitizeAndFormatTextBox(txt_fname, "Name", True, MaxFirstNameLength)
    End Sub

    Private Sub txt_mname_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txt_mname.KeyPress
        HandleRestrictedKeyPress(e, "Name")
    End Sub

    Private Sub txt_mname_TextChanged(sender As Object, e As EventArgs) Handles txt_mname.TextChanged
        SanitizeAndFormatTextBox(txt_mname, "Name", True, MaxMiddleNameLength)
    End Sub

    Private Sub txt_lname_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txt_lname.KeyPress
        HandleRestrictedKeyPress(e, "LastName")
    End Sub

    Private Sub txt_lname_TextChanged(sender As Object, e As EventArgs) Handles txt_lname.TextChanged
        SanitizeAndFormatTextBox(txt_lname, "LastName", True, MaxLastNameLength)
    End Sub

    Private Sub txt_address_KeyPress(sender As Object, e As KeyPressEventArgs) Handles txt_address.KeyPress
        HandleRestrictedKeyPress(e, "Address")
    End Sub

    Private Sub txt_address_TextChanged(sender As Object, e As EventArgs) Handles txt_address.TextChanged
        SanitizeAndFormatTextBox(txt_address, "Address", True, MaxAddressLength)
    End Sub

    Private Function IsValidAddress(ByVal rawAddress As String, ByRef errorMessage As String) As Boolean
        Dim address As String = System.Text.RegularExpressions.Regex.Replace(rawAddress.Trim(), "\s+", " ")

        If address.Length < MinAddressLength Then
            errorMessage = $"Address must be at least {MinAddressLength} characters."
            Return False
        End If

        If address.Length > MaxAddressLength Then
            errorMessage = $"Address must not exceed {MaxAddressLength} characters."
            Return False
        End If

        If Not System.Text.RegularExpressions.Regex.IsMatch(address, "^[A-Za-z0-9\s\#\.\-\/,]+$") Then
            errorMessage = "Address contains invalid symbols. Use only letters, numbers, spaces, #, ., -, /, or commas."
            Return False
        End If

        Dim letterCount As Integer = address.Count(Function(c) Char.IsLetter(c))
        If letterCount < 3 Then
            errorMessage = "Please enter a valid street, barangay, or city name."
            Return False
        End If

        Dim words() As String = address.Split(New Char() {" "c, ","c}, StringSplitOptions.RemoveEmptyEntries)
        If words.Length < 2 Then
            errorMessage = "Please enter a complete address (e.g., Street/Barangay and City)."
            Return False
        End If

        If System.Text.RegularExpressions.Regex.IsMatch(address, "(.)\1{3,}", System.Text.RegularExpressions.RegexOptions.IgnoreCase) Then
            errorMessage = "Address appears invalid due to repeated characters."
            Return False
        End If

        Dim lowerAddr As String = address.ToLowerInvariant()
        Dim blockedTerms() As String = {"asdf", "qwer", "zxcv", "test", "none", "n/a", "sample", "address"}
        For Each term As String In blockedTerms
            If lowerAddr = term OrElse lowerAddr.StartsWith(term & " ") Then
                errorMessage = "Please enter a real residential address."
                Return False
            End If
        Next

        Return True
    End Function

    Sub load_extensions()
        cb_ext.Items.Clear()
        cb_ext.Items.AddRange(New Object() {
            "",
            "Jr.",
            "Sr.",
            "II",
            "III",
            "IV",
            "V",
            "VI",
            "VII",
            "VIII",
            "IX",
            "X",
            "1st",
            "2nd",
            "3rd"
        })
        cb_ext.SelectedIndex = 0
    End Sub

    Private Sub Staff_add_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ConfigureTextBoxLimits()
        EnsureConnectionOpen()
        load_status()
        load_extensions()
        cb_position.SelectedIndex = 0
        ' cb_status.SelectedIndex = 0
        'AutoNumber()
        dtp_datestart.MaxDate = DateTime.Now
        readfingerprint()
        CenterWithinPanel1()
    End Sub

    Private Sub Staff_add_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub Staff_add_Resize(sender As Object, e As EventArgs) Handles Me.Resize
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

    Private Function GetMiddleNameDbValue() As Object
        Dim mname As String = txt_mname.Text.Trim()
        If String.IsNullOrWhiteSpace(mname) Then
            Return DBNull.Value
        End If
        Return mname
    End Function

    Private Function ValidateEmployeeInputs() As Boolean
        ConfigureTextBoxLimits()

        SanitizeAndFormatTextBox(Txt_EmpID, "EmpID", False, MaxEmpIdLength)
        SanitizeAndFormatTextBox(txt_fname, "Name", True, MaxFirstNameLength)
        SanitizeAndFormatTextBox(txt_mname, "Name", True, MaxMiddleNameLength)
        SanitizeAndFormatTextBox(txt_lname, "LastName", True, MaxLastNameLength)
        txt_address.Text = System.Text.RegularExpressions.Regex.Replace(CapitalizeWords(txt_address.Text.Trim()), "\s+", " ")
        SanitizeAndFormatTextBox(txt_address, "Address", True, MaxAddressLength)

        Dim empId As String = Txt_EmpID.Text.Trim()
        Dim fname As String = txt_fname.Text.Trim()
        Dim mname As String = txt_mname.Text.Trim()
        Dim lname As String = txt_lname.Text.Trim()
        Dim address As String = txt_address.Text.Trim()

        If String.IsNullOrWhiteSpace(empId) OrElse
           String.IsNullOrWhiteSpace(fname) OrElse
           String.IsNullOrWhiteSpace(lname) OrElse
           String.IsNullOrWhiteSpace(address) Then
            MsgBox("Please fill in all required fields.", MsgBoxStyle.Exclamation, "Missing Information")
            Return False
        End If

        If empId.Length < MinEmpIdLength OrElse empId.Length > MaxEmpIdLength Then
            MsgBox($"Employee ID must be between {MinEmpIdLength} and {MaxEmpIdLength} characters.", MsgBoxStyle.Exclamation, "Invalid Input")
            Txt_EmpID.Focus()
            Return False
        End If

        If fname.Length < MinFirstNameLength OrElse fname.Length > MaxFirstNameLength Then
            MsgBox($"First Name must be between {MinFirstNameLength} and {MaxFirstNameLength} characters.", MsgBoxStyle.Exclamation, "Invalid Input")
            txt_fname.Focus()
            Return False
        End If

        If Not String.IsNullOrWhiteSpace(mname) Then
            If mname.Length < MinMiddleNameLength OrElse mname.Length > MaxMiddleNameLength Then
                MsgBox($"Middle Name must be between {MinMiddleNameLength} and {MaxMiddleNameLength} characters.", MsgBoxStyle.Exclamation, "Invalid Input")
                txt_mname.Focus()
                Return False
            End If
        End If

        If lname.Length < MinLastNameLength OrElse lname.Length > MaxLastNameLength Then
            MsgBox($"Last Name must be between {MinLastNameLength} and {MaxLastNameLength} characters.", MsgBoxStyle.Exclamation, "Invalid Input")
            txt_lname.Focus()
            Return False
        End If

        Dim addrError As String = ""
        If Not IsValidAddress(address, addrError) Then
            MsgBox(addrError, MsgBoxStyle.Exclamation, "Invalid Address")
            txt_address.Focus()
            Return False
        End If

        If pb_empimage.Image Is Nothing Then
            MsgBox("Please select an employee image.", MsgBoxStyle.Exclamation, "Missing Image")
            Return False
        End If

        Return True
    End Function

    Sub CreateNewAutoNumber()
        Try
            Using cmd As SqlCommand = CreateCommand("SP_AutoNumber", CommandType.StoredProcedure)
                cmd.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "EMP"
                cmd.ExecuteScalar()
            End Using
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Sub AutoNumber()
        Dim sql As String = "SELECT MAX(NewNumber) FROM Autonumber WITH (NOLOCK) WHERE pfx = @pfx"

        Using cmd As SqlCommand = CreateCommand(sql, CommandType.Text)
            cmd.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "EMP"
            Dim result As Object = cmd.ExecuteScalar()

            If result Is Nothing OrElse IsDBNull(result) Then
                CreateNewAutoNumber()
                Using cmdRetry As SqlCommand = CreateCommand(sql, CommandType.Text)
                    cmdRetry.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "EMP"
                    Dim retryResult As Object = cmdRetry.ExecuteScalar()
                    Txt_EmpID.Text = If(retryResult IsNot Nothing AndAlso Not IsDBNull(retryResult), retryResult.ToString(), "")
                End Using
            Else
                Txt_EmpID.Text = result.ToString()
            End If
        End Using
    End Sub

    Sub load_status()
        cb_status.Items.Clear()
        With cb_status
            .Items.Add("Active")
            .Items.Add("Resign")
            ' .SelectedIndex = 0
        End With
    End Sub

    Sub readfingerprint()
        DataGridView1.Rows.Clear()
        Dim empId As String = Txt_EmpID.Text.Trim()
        If String.IsNullOrWhiteSpace(empId) Then Return

        Dim sqlWithNote As String = "SELECT RecNo, FingerNote FROM dbo.FingerPirnt_tbl WITH (NOLOCK) WHERE Staff_id = @Staff_id ORDER BY RecNo ASC"
        Dim sqlFallback As String = "SELECT RecNo FROM dbo.FingerPirnt_tbl WITH (NOLOCK) WHERE Staff_id = @Staff_id ORDER BY RecNo ASC"

        Try
            Using cmd As SqlCommand = CreateCommand(sqlWithNote, CommandType.Text)
                cmd.Parameters.Add("@Staff_id", SqlDbType.VarChar, 50).Value = empId
                Using dr As SqlDataReader = cmd.ExecuteReader()
                    While dr.Read()
                        Dim recNoStr As String = If(IsDBNull(dr("RecNo")), "", dr("RecNo").ToString().Trim())
                        Dim fingerNoteStr As String = If(IsDBNull(dr("FingerNote")), "", dr("FingerNote").ToString().Trim())
                        DataGridView1.Rows.Add(recNoStr, "Delete", fingerNoteStr)
                    End While
                End Using
            End Using
        Catch ex As SqlException When ex.Number = 207
            Using cmdFallback As SqlCommand = CreateCommand(sqlFallback, CommandType.Text)
                cmdFallback.Parameters.Add("@Staff_id", SqlDbType.VarChar, 50).Value = empId
                Using drFallback As SqlDataReader = cmdFallback.ExecuteReader()
                    While drFallback.Read()
                        Dim recNoStr As String = If(IsDBNull(drFallback("RecNo")), "", drFallback("RecNo").ToString().Trim())
                        DataGridView1.Rows.Add(recNoStr, "Delete", "")
                    End While
                End Using
            End Using
        End Try
    End Sub

    Private Sub DeleteFingerprintsForCurrentStaff()
        Dim empId As String = Txt_EmpID.Text.Trim()
        If String.IsNullOrWhiteSpace(empId) Then Return

        Dim sql As String = "DELETE FROM dbo.FingerPirnt_tbl WHERE Staff_id = @Staff_id"
        Using cmd As SqlCommand = CreateCommand(sql, CommandType.Text)
            cmd.Parameters.Add("@Staff_id", SqlDbType.VarChar, 50).Value = empId
            cmd.ExecuteNonQuery()
        End Using
        DataGridView1.Rows.Clear()
    End Sub

    Sub clearall()
        isFormattingText = True
        Try
            Txt_EmpID.Clear()
            txt_fname.Clear()
            txt_mname.Clear()
            txt_lname.Clear()
            txt_address.Clear()
        Finally
            isFormattingText = False
        End Try

        If cb_ext.Items.Count = 0 Then
            load_extensions()
        End If
        If cb_ext.Items.Count > 0 Then
            cb_ext.SelectedIndex = 0
        End If

        If cb_position.Items.Count > 0 Then
            cb_position.SelectedIndex = 0
        End If

        If cb_status.Items.Count = 0 Then
            load_status()
        End If
        If cb_status.Items.Count > 0 Then
            cb_status.SelectedIndex = 0
        End If

        If pb_empimage.Image IsNot Nothing Then
            pb_empimage.Image.Dispose()
            pb_empimage.Image = Nothing
        End If
        DataGridView1.Rows.Clear()
    End Sub

    Sub createnewemployee()
        Using ms As New MemoryStream()
            pb_empimage.Image.Save(ms, pb_empimage.Image.RawFormat)

            Dim insertSql As String = "INSERT INTO Staff_Tbl (Staffid,Fname,Mname,Lname,Extension,Address,Position,Status,Date_Start,Emp_image) " &
                                    "VALUES (@Staffid,@Fname,@Mname,@Lname,@Extension,@Address,@Position,@Status,@Date_Start,@Emp_image)"
            Using cmd As SqlCommand = CreateCommand(insertSql, CommandType.Text)
                cmd.Parameters.Add("@Staffid", SqlDbType.VarChar, 50).Value = Txt_EmpID.Text.Trim()
                cmd.Parameters.Add("@Fname", SqlDbType.VarChar, 100).Value = txt_fname.Text.Trim()
                cmd.Parameters.Add("@Mname", SqlDbType.VarChar, 100).Value = GetMiddleNameDbValue()
                cmd.Parameters.Add("@Lname", SqlDbType.VarChar, 100).Value = txt_lname.Text.Trim()
                cmd.Parameters.Add("@Extension", SqlDbType.VarChar, 50).Value = cb_ext.Text.Trim()
                cmd.Parameters.Add("@Address", SqlDbType.VarChar, 255).Value = txt_address.Text.Trim()
                cmd.Parameters.Add("@Position", SqlDbType.VarChar, 100).Value = cb_position.Text
                cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = cb_status.Text
                cmd.Parameters.Add("@Date_Start", SqlDbType.Date).Value = dtp_datestart.Value.Date
                cmd.Parameters.Add("@Emp_image", SqlDbType.VarBinary, -1).Value = ms.ToArray()
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub LinkLabel1_LinkClicked(sender As Object, e As LinkLabelLinkClickedEventArgs) Handles LinkLabel1.LinkClicked
        OpenFileDialog1.FileName = ""
        OpenFileDialog1.Filter = "Image Files(*.jpg; *.jpeg; *.gif; *.bmp)|*.jpg; *.jpeg; *.gif; *.bmp"
        If OpenFileDialog1.ShowDialog() = Windows.Forms.DialogResult.OK Then
            pb_empimage.Image = Image.FromFile(OpenFileDialog1.FileName)
        End If
    End Sub

    Private Sub cb_status_SelectedIndexChanged_1(sender As Object, e As EventArgs) Handles cb_status.SelectedIndexChanged
        dtp_dateend.Enabled = (cb_status.SelectedIndex = 1)
    End Sub

    Sub updateEmployee()
        Using ms As New MemoryStream()
            pb_empimage.Image.Save(ms, pb_empimage.Image.RawFormat)

            If cb_status.SelectedIndex = 0 Then
                Dim updateSql As String = "UPDATE Staff_Tbl SET Fname = @Fname, Mname = @Mname, Lname = @Lname, Extension = @Extension, " &
                                        "Address = @Address, Position = @Position, Status = @Status, Date_Start = @Date_Start, Emp_image = @Emp_image " &
                                        "WHERE Staffid = @Staffid"
                Using cmd As SqlCommand = CreateCommand(updateSql, CommandType.Text)
                    cmd.Parameters.Add("@Staffid", SqlDbType.VarChar, 50).Value = Txt_EmpID.Text.Trim()
                    cmd.Parameters.Add("@Fname", SqlDbType.VarChar, 100).Value = txt_fname.Text.Trim()
                    cmd.Parameters.Add("@Mname", SqlDbType.VarChar, 100).Value = GetMiddleNameDbValue()
                    cmd.Parameters.Add("@Lname", SqlDbType.VarChar, 100).Value = txt_lname.Text.Trim()
                    cmd.Parameters.Add("@Extension", SqlDbType.VarChar, 50).Value = cb_ext.Text.Trim()
                    cmd.Parameters.Add("@Address", SqlDbType.VarChar, 255).Value = txt_address.Text.Trim()
                    cmd.Parameters.Add("@Position", SqlDbType.VarChar, 100).Value = cb_position.Text
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = cb_status.Text
                    cmd.Parameters.Add("@Date_Start", SqlDbType.Date).Value = dtp_datestart.Value.Date
                    cmd.Parameters.Add("@Emp_image", SqlDbType.VarBinary, -1).Value = ms.ToArray()
                    cmd.ExecuteNonQuery()
                End Using
            ElseIf cb_status.SelectedIndex = 1 Then
                Dim updateSql As String = "UPDATE Staff_Tbl SET Fname = @Fname, Mname = @Mname, Lname = @Lname, Extension = @Extension, " &
                                        "Address = @Address, Position = @Position, Status = @Status, Date_Start = @Date_Start, Date_End = @Date_End, Emp_image = @Emp_image " &
                                        "WHERE Staffid = @Staffid"
                Using cmd As SqlCommand = CreateCommand(updateSql, CommandType.Text)
                    cmd.Parameters.Add("@Staffid", SqlDbType.VarChar, 50).Value = Txt_EmpID.Text.Trim()
                    cmd.Parameters.Add("@Fname", SqlDbType.VarChar, 100).Value = txt_fname.Text.Trim()
                    cmd.Parameters.Add("@Mname", SqlDbType.VarChar, 100).Value = GetMiddleNameDbValue()
                    cmd.Parameters.Add("@Lname", SqlDbType.VarChar, 100).Value = txt_lname.Text.Trim()
                    cmd.Parameters.Add("@Extension", SqlDbType.VarChar, 50).Value = cb_ext.Text.Trim()
                    cmd.Parameters.Add("@Address", SqlDbType.VarChar, 255).Value = txt_address.Text.Trim()
                    cmd.Parameters.Add("@Position", SqlDbType.VarChar, 100).Value = cb_position.Text
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 50).Value = cb_status.Text
                    cmd.Parameters.Add("@Date_Start", SqlDbType.Date).Value = dtp_datestart.Value.Date
                    cmd.Parameters.Add("@Date_End", SqlDbType.Date).Value = dtp_dateend.Value.Date
                    cmd.Parameters.Add("@Emp_image", SqlDbType.VarBinary, -1).Value = ms.ToArray()
                    cmd.ExecuteNonQuery()
                End Using
            End If
        End Using
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        If e.RowIndex >= 0 AndAlso e.ColumnIndex = 1 Then
            Dim confirm = MsgBox("Are you sure you want to delete this fingerprint record?", MsgBoxStyle.YesNo, "Confirm Delete")
            If confirm = MsgBoxResult.Yes Then
                Dim recNoVal As String = If(DataGridView1.Item(0, e.RowIndex).Value IsNot Nothing,
                                        DataGridView1.Item(0, e.RowIndex).Value.ToString().Trim(), "")
                If Not String.IsNullOrWhiteSpace(recNoVal) Then
                    Dim sql As String = "DELETE FROM dbo.FingerPirnt_tbl WHERE RecNo = @RecNo"
                    Using cmd As SqlCommand = CreateCommand(sql, CommandType.Text)
                        cmd.Parameters.Add("@RecNo", SqlDbType.VarChar, 50).Value = recNoVal
                        cmd.ExecuteNonQuery()
                    End Using
                End If
                readfingerprint()
            End If
        End If
    End Sub

    Sub addsavebutton()
        isEditMode = False
        Panel1.Controls.Clear()

        Dim btnSave As New Button() With {
            .Text = "Save",
            .Name = "btnSave",
            .Size = New Size(159, 35),
            .Location = New Point(10, 10),
            .BackColor = Color.RoyalBlue,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }
        AddHandler btnSave.Click, AddressOf BtnSave_Click

        Dim btnCancel As New Button() With {
            .Text = "Cancel",
            .Name = "btnCancel",
            .Size = New Size(159, 35),
            .Location = New Point(btnSave.Right + 15, 10),
            .BackColor = Color.Crimson,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }
        AddHandler btnCancel.Click, AddressOf BtnCancel_Click

        Panel1.Controls.Add(btnSave)
        Panel1.Controls.Add(btnCancel)
    End Sub

    Private Sub BtnSave_Click(sender As Object, e As EventArgs)
        If Not ValidateEmployeeInputs() Then Return

        Dim existingid As Boolean = False
        Dim existingname As Boolean = False
        Dim inputFname As String = txt_fname.Text.Trim()
        Dim inputMname As String = txt_mname.Text.Trim()
        Dim inputLname As String = txt_lname.Text.Trim()

        Dim checkSql As String = "SELECT Staffid, Fname, Mname, Lname FROM Staff_Tbl WITH (NOLOCK)"
        Using cmd As SqlCommand = CreateCommand(checkSql, CommandType.Text)
            Using dr As SqlDataReader = cmd.ExecuteReader()
                While dr.Read()
                    Dim dbMname As String = If(IsDBNull(dr("Mname")), "", dr("Mname").ToString().Trim())
                    If dr("Staffid").ToString().Equals(Txt_EmpID.Text.Trim(), StringComparison.OrdinalIgnoreCase) Then
                        existingid = True
                    ElseIf dr("Fname").ToString().Equals(inputFname, StringComparison.OrdinalIgnoreCase) AndAlso
                           dbMname.Equals(inputMname, StringComparison.OrdinalIgnoreCase) AndAlso
                           dr("Lname").ToString().Equals(inputLname, StringComparison.OrdinalIgnoreCase) Then
                        existingname = True
                    End If
                End While
            End Using
        End Using

        If existingid Then
            MsgBox("Employee ID already exists. Please use a different ID.", MsgBoxStyle.Exclamation, "Duplicate ID")
        ElseIf existingname Then
            MsgBox("Employee name already exists. Please use a different name.", MsgBoxStyle.Exclamation, "Duplicate Name")
        Else
            createnewemployee()
            CreateNewAutoNumber()
            AutoNumber()
            clearall()
            MsgBox("New Employee Added Successfully!", MsgBoxStyle.Information, "Success")
            Staff_register.readEmployee("SELECT Staffid, Fname, Mname, Lname, Extension, Address, Position, Status, Date_Start, Date_End " &
                                          "FROM Staff_Tbl WITH (NOLOCK) WHERE Status = 'Active' ORDER BY Staffid ASC")
            Me.Close()
        End If
    End Sub

    Private Sub BtnCancel_Click(sender As Object, e As EventArgs)
        Try
            If Not isEditMode Then
                DeleteFingerprintsForCurrentStaff()
            End If
            clearall()
        Catch ex As Exception
            MsgBox("Error cancelling: " & ex.Message, MsgBoxStyle.Exclamation, "Cancel Error")
        Finally
            Me.Close()
        End Try
    End Sub

    Sub addupdatebutton()
        isEditMode = True
        Panel1.Controls.Clear()

        Dim btnUpdate As New Button() With {
            .Text = "Update",
            .Name = "btnUpdate",
            .Size = New Size(159, 35),
            .Location = New Point(10, 10),
            .BackColor = Color.RoyalBlue,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }
        AddHandler btnUpdate.Click, AddressOf BtnUpdate_Click

        Dim btnCancel As New Button() With {
            .Text = "Cancel",
            .Name = "btnCancel",
            .Size = New Size(159, 35),
            .Location = New Point(btnUpdate.Right + 15, 10),
            .BackColor = Color.Crimson,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }
        AddHandler btnCancel.Click, AddressOf BtnCancel_Click

        Panel1.Controls.Add(btnUpdate)
        Panel1.Controls.Add(btnCancel)
    End Sub

    Private Sub BtnUpdate_Click(sender As Object, e As EventArgs)
        If Not ValidateEmployeeInputs() Then Return

        updateEmployee()
        AutoNumber()
        clearall()
        MsgBox("New Employee Updated Successfully!", MsgBoxStyle.Information, "Success")
        Staff_register.readEmployee("SELECT Staffid, Fname, Mname, Lname, Extension, Address, Position, Status, Date_Start, Date_End " &
                                      "FROM Staff_Tbl WITH (NOLOCK) WHERE Status = 'Active' ORDER BY Staffid ASC")
        Me.Close()
    End Sub

    Private Sub btn_addfinger_Click(sender As Object, e As EventArgs) Handles btn_addfinger.Click
        FingerprintScan.ShowDialog()
    End Sub

    Private Sub cb_ext_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cb_ext.SelectedIndexChanged

    End Sub
End Class