Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.IO
Imports System.Linq
Imports System.Text.RegularExpressions

Public Class AddUser
    Dim confirmpass As Boolean = False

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

    Private Sub AddUser_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        CenterWithinPanel1()
    End Sub

    Private Sub AddUser_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub AddUser_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
    End Sub

    Sub loadupdatebuttons()
        Panel3.Controls.Clear()
        Dim updatebutton As New Button
        Dim cancel As New Button
        With updatebutton
            .Name = "UpdateButton"
            .Text = "Update"
            .Size = New Size(182, 23)
            .BackColor = Color.SeaGreen
            .ForeColor = Color.White
            .FlatAppearance.BorderSize = 0
            .FlatStyle = FlatStyle.Flat
            .Location = New Point(13, 24)
        End With
        With cancel
            .Name = "Cancel"
            .Text = "Cancel"
            .Size = New Size(182, 23)
            .BackColor = Color.DarkRed
            .ForeColor = Color.White
            .FlatAppearance.BorderSize = 0
            .FlatStyle = FlatStyle.Flat
            .Location = New Point(233, 24)
        End With

        AddHandler updatebutton.Click, AddressOf Updatebutton_Click
        AddHandler cancel.Click, AddressOf Cancel_Click
        Panel3.Controls.Add(updatebutton)
        Panel3.Controls.Add(cancel)
    End Sub

    Private Sub Updatebutton_Click()
        If TextBox2.Text = "" Then
            MsgBox("First name is required!", MsgBoxStyle.Critical, "Error")
        ElseIf confirmpass = False Then
            MsgBox("Password does not match!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox3.Text = "" Then
            MsgBox("Middle name is required!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox4.Text = "" Then
            MsgBox("Last name is required!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox6.Text = "" Then
            MsgBox("Username is required!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox7.Text = "" Then
            MsgBox("Password is required!", MsgBoxStyle.Critical, "Error")
        ElseIf ComboBox1.SelectedIndex = -1 Then
            MsgBox("User level is required!", MsgBoxStyle.Critical, "Error")
        ElseIf Not IsValidPassword(TextBox7.Text) Then
            MessageBox.Show("Password must be 8–16 characters long, contain at least one uppercase letter, one lowercase letter, one special character, and no spaces.",
                                "Invalid Password", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            TextBox7.Focus()
        Else
            updateuser()
            MsgBox("User has been updated successfully!", MsgBoxStyle.Information, "Information")
            AutoNumber()
            clearfields()
            UserManagement.loadusers()
            Me.Close()
        End If
    End Sub

    Sub updateuser()
        str = "Update Users set Username=@Username,Password=@Password,Fname=@Fname,Mname=@Mname,Lname=@Lname,Suffix=@Suffix,Userlevel=@Userlevel,Userimage=@Userimage where UserID=@UserID"
        cmd = New SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@UserID", TextBox1.Text)
            .Parameters.AddWithValue("@Username", TextBox6.Text)
            .Parameters.AddWithValue("@Password", HashPassword(TextBox7.Text))
            .Parameters.AddWithValue("@Fname", TextBox2.Text)
            .Parameters.AddWithValue("@Mname", TextBox3.Text)
            .Parameters.AddWithValue("@Lname", TextBox4.Text)
            .Parameters.AddWithValue("@Suffix", TextBox5.Text)
            .Parameters.AddWithValue("@Userlevel", ComboBox1.SelectedItem.ToString())
            If PictureBox1.Image IsNot Nothing Then
                Dim ms As New MemoryStream()
                PictureBox1.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg)
                Dim imageBytes As Byte() = ms.ToArray()
                .Parameters.AddWithValue("@Userimage", imageBytes)
            Else
                .Parameters.AddWithValue("@Userimage", DBNull.Value)
            End If
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Sub loadsavebuttons()
        Panel3.Controls.Clear()
        Dim savebutton As New Button
        Dim cancel As New Button
        With savebutton
            .Name = "Savebutton"
            .Text = "Save"
            .Size = New Size(182, 23)
            .BackColor = Color.DarkBlue
            .ForeColor = Color.White
            .FlatAppearance.BorderSize = 0
            .FlatStyle = FlatStyle.Flat
            .Location = New Point(13, 24)
        End With
        With cancel
            .Name = "Cancel"
            .Text = "Cancel"
            .Size = New Size(182, 23)
            .BackColor = Color.DarkRed
            .ForeColor = Color.White
            .FlatAppearance.BorderSize = 0
            .FlatStyle = FlatStyle.Flat
            .Location = New Point(233, 24)
        End With

        AddHandler savebutton.Click, AddressOf Savebutton_Click
        AddHandler cancel.Click, AddressOf Cancel_Click
        Panel3.Controls.Add(savebutton)
        Panel3.Controls.Add(cancel)
    End Sub

    Private Sub Cancel_Click(sender As Object, e As EventArgs)
        Me.Close()
    End Sub

    Private Sub Savebutton_Click()
        Dim existingid As Boolean = False
        Dim existingname As Boolean = False

        str = "Select * from Users"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            If dr("UserID").ToString.Equals(TextBox1.Text) Then
                existingid = True
            ElseIf dr("Fname").ToString.Equals(TextBox2.Text) And dr("Mname").ToString.Equals(TextBox3.Text) And dr("Lname").ToString.Equals(TextBox4.Text) And
                   dr("Suffix").ToString.Equals(TextBox5.Text) Then
                existingname = True
            End If
        End While
        dr.Close()
        cmd.Dispose()

        If existingid = True Then
            MsgBox("User ID already exists!", MsgBoxStyle.Critical, "Error")
        ElseIf existingname = True Then
            MsgBox("User name already exists!", MsgBoxStyle.Critical, "Error")
        ElseIf confirmpass = False Then
            MsgBox("Password does not match!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox2.Text = "" Then
            MsgBox("First name is required!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox3.Text = "" Then
            MsgBox("Middle name is required!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox4.Text = "" Then
            MsgBox("Last name is required!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox6.Text = "" Then
            MsgBox("Username is required!", MsgBoxStyle.Critical, "Error")
        ElseIf TextBox7.Text = "" Then
            MsgBox("Password is required!", MsgBoxStyle.Critical, "Error")
        ElseIf ComboBox1.SelectedIndex = -1 Then
            MsgBox("User level is required!", MsgBoxStyle.Critical, "Error")
        ElseIf Not IsValidPassword(TextBox7.Text) Then
            MessageBox.Show("Password must be 8–16 characters long, contain at least one uppercase letter, one lowercase letter, one special character, and no spaces.",
                                "Invalid Password", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            TextBox7.Focus()
        Else
            str = "Insert into Users (UserID,Username,Password,Fname,Mname,Lname,Suffix,Userlevel,Userimage) values (@UserID,@Username,@Password,@Fname,@Mname,@Lname,@Suffix,@Userlevel,@Userimage)"
            cmd = New SqlCommand(str, sqlconn)
            With cmd
                .Parameters.AddWithValue("@UserID", TextBox1.Text)
                .Parameters.AddWithValue("@Username", TextBox6.Text)
                .Parameters.AddWithValue("@Password", HashPassword(TextBox7.Text))
                .Parameters.AddWithValue("@Fname", TextBox2.Text)
                .Parameters.AddWithValue("@Mname", TextBox3.Text)
                .Parameters.AddWithValue("@Lname", TextBox4.Text)
                .Parameters.AddWithValue("@Suffix", TextBox5.Text)
                .Parameters.AddWithValue("@Userlevel", ComboBox1.SelectedItem.ToString())
                If PictureBox1.Image IsNot Nothing Then
                    Dim ms As New MemoryStream()
                    PictureBox1.Image.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg)
                    Dim imageBytes As Byte() = ms.ToArray()
                    .Parameters.AddWithValue("@Userimage", imageBytes)
                Else
                    .Parameters.AddWithValue("@Userimage", DBNull.Value)
                End If
            End With
            cmd.ExecuteNonQuery()
            cmd.Dispose()
            MsgBox("New user has been added successfully!", MsgBoxStyle.Information, "Information")
            CreateNewAutoNumber()
            AutoNumber()
            clearfields()
            UserManagement.loadusers()
            Me.Close()
        End If
    End Sub

    Sub clearfields()
        TextBox2.Clear()
        TextBox3.Clear()
        TextBox4.Clear()
        TextBox5.Clear()
        TextBox6.Clear()
        TextBox7.Clear()
        TextBox8.Clear()
        ComboBox1.SelectedIndex = -1
        PictureBox1.Image = Nothing
    End Sub

    Private Function IsValidPassword(password As String) As Boolean
        Dim pattern As String = "^(?=.*[a-z])(?=.*[A-Z])(?=.*[^a-zA-Z0-9\s])\S{8,16}$"
        Return Regex.IsMatch(password, pattern)
    End Function

    Sub loadusers()
        Dim existingSuperAdmin As Boolean = False
        With ComboBox1
            .Items.Clear()
            .DropDownStyle = ComboBoxStyle.DropDownList
            str = "Select * from Users where Userlevel = 'SuperAdmin'"
            cmd = New SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            If dr.HasRows Then
                existingSuperAdmin = True
            End If
            dr.Close()
            cmd.Dispose()

            If existingSuperAdmin = True Then
                .Items.Add("Cashier")
                .Items.Add("Owner")
                .Items.Add("Manager")
            Else
                .Items.Add("SuperAdmin")
                .Items.Add("Cashier")
                .Items.Add("Owner")
                .Items.Add("Manager")
            End If
        End With
    End Sub

    Private Sub PictureBox1_Click(sender As Object, e As EventArgs) Handles PictureBox1.Click
        OpenFileDialog1.FileName = ""
        OpenFileDialog1.Filter = "JPG Files(*.jpg)|*.jpg"
        If OpenFileDialog1.ShowDialog = Windows.Forms.DialogResult.OK Then
            PictureBox1.Image = Image.FromFile(OpenFileDialog1.FileName)
        End If
    End Sub

    Sub CreateNewAutoNumber()
        Try
            Dim cmd As New SqlCommand
            With cmd
                .Connection = sqlconn
                .CommandText = "SP_AutoNumber"
                .CommandType = CommandType.StoredProcedure
                .Parameters.AddWithValue("@pfx", "UID")
            End With
            cmd.ExecuteScalar()
            cmd.Dispose()
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Sub AutoNumber()
        Dim number As String
        str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@Pfx", "UID")
            If IsDBNull(cmd.ExecuteScalar) Then
                CreateNewAutoNumber()
                Dim number1 As String
                str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
                cmd = New SqlClient.SqlCommand(str, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@pfx", "UID")
                    number1 = Convert.ToString(cmd.ExecuteScalar)
                    TextBox1.Text = number1
                End With
                cmd.ExecuteNonQuery()
                cmd.Dispose()
            Else
                number = Convert.ToString(cmd.ExecuteScalar)
                TextBox1.Text = number
            End If
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        If TextBox7.PasswordChar = "●" Then
            Button1.BackgroundImage = My.Resources.visibility_off_24dp_2854C5_FILL0_wght400_GRAD0_opsz24
            TextBox7.PasswordChar = ""
        Else
            Button1.BackgroundImage = My.Resources.visibility_24dp_2854C5_FILL0_wght400_GRAD0_opsz24
            TextBox7.PasswordChar = "●"
        End If
    End Sub

    Private Sub Button2_Click(sender As Object, e As EventArgs) Handles Button2.Click
        If TextBox8.PasswordChar = "●" Then
            Button2.BackgroundImage = My.Resources.visibility_off_24dp_2854C5_FILL0_wght400_GRAD0_opsz24
            TextBox8.PasswordChar = ""
        Else
            Button2.BackgroundImage = My.Resources.visibility_24dp_2854C5_FILL0_wght400_GRAD0_opsz24
            TextBox8.PasswordChar = "●"
        End If
    End Sub

    Private Sub TextBox8_TextChanged(sender As Object, e As EventArgs) Handles TextBox8.TextChanged

    End Sub

    Private Sub TextBox8_Validated(sender As Object, e As EventArgs) Handles TextBox8.Validated
        If TextBox8.Text = TextBox7.Text Then
            confirmpass = True
        Else
            confirmpass = False
            MsgBox("Failed to confirmed password", MsgBoxStyle.Critical)
            TextBox8.Focus()
        End If
    End Sub

    Private Sub TextBox7_TextChanged(sender As Object, e As EventArgs) Handles TextBox7.TextChanged

    End Sub

    Private Sub TextBox7_Validated(sender As Object, e As EventArgs) Handles TextBox7.Validated

    End Sub
End Class