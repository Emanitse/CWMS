Imports System.Data.SqlClient
Imports System.Linq

Public Class Categorymanager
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

    Private Sub Categorymanager_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        AutoNumber()
        Addbutton()
        readcategory()
        CenterWithinPanel1()
    End Sub

    Private Sub Categorymanager_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub Categorymanager_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
    End Sub

    Sub readcategory()
        DataGridView1.Rows.Clear()
        str = "SELECT * FROM Category_tbl order by CAT ASC"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr("CAT"), dr("v_type"), dr("Category"), "Edit", "Delete")
        End While
        dr.Close()
        cmd.Dispose()
    End Sub

    Sub AutoNumber()
        Dim number As String
        str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@pfx", "CAT")
            If IsDBNull(cmd.ExecuteScalar) Then
                CreateNewAutoNumber()
                Dim number1 As String
                str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
                cmd = New SqlClient.SqlCommand(str, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@pfx  ", "CAT")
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

    Sub CreateNewAutoNumber()
        Try
            Dim cmd As New SqlCommand
            With cmd
                .Connection = sqlconn
                .CommandText = "SP_AutoNumber"
                .CommandType = CommandType.StoredProcedure
                .Parameters.AddWithValue("@pfx", "CAT")
            End With
            cmd.ExecuteScalar()
            cmd.Dispose()
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Sub Addbutton()
        Panel1.Controls.Clear()

        Dim btnadd As New Button()
        btnadd.Text = "Add Category"
        btnadd.Name = "btn_addcategory"
        btnadd.Size = New Size(151, 23)
        btnadd.Location = New Point(184, 3)
        btnadd.BackColor = Color.RoyalBlue
        btnadd.ForeColor = Color.White
        btnadd.FlatStyle = FlatStyle.Flat

        Dim btncancel As New Button()
        btncancel.Text = "Cancel"
        btncancel.Name = "btn_cncl"
        btncancel.Size = New Size(151, 23)
        btncancel.Location = New Point(341, 3)
        btncancel.BackColor = Color.Red
        btncancel.ForeColor = Color.Black
        btncancel.FlatStyle = FlatStyle.Flat

        ' Link the Save button to its click event
        AddHandler btnadd.Click, AddressOf savecategory_Click
        AddHandler btncancel.Click, AddressOf cancelcategory_Click
        Panel1.Controls.Add(btnadd)
        Panel1.Controls.Add(btncancel)
    End Sub

    Private Sub cancelcategory_Click(sender As Object, e As EventArgs)
        Me.Close()
    End Sub

    Private Sub savecategory_Click(sender As Object, e As EventArgs)
        Dim existingcat As Boolean = False
        Dim existingname As Boolean = False
        str = "SELECT * FROM Category_tbl"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            If dr("CAT").ToString.Equals(TextBox1.Text) Then
                existingcat = True
            ElseIf dr("Category").ToString.Equals(TextBox2.Text) Then
                existingname = True
            End If
        End While
        dr.Close()
        cmd.Dispose()
        If existingcat = True Then
            MsgBox("Category already exists!", vbExclamation, "Duplicate Category")
        ElseIf existingname = True Then
            MsgBox("Category name already exists!", vbExclamation, "Duplicate Category Name")
        ElseIf TextBox2.Text = "" Then
            MsgBox("Please fill up the category name", vbExclamation, "Category Name")
            Exit Sub
        End If
        str = "INSERT INTO Category_tbl (CAT,Category,v_type) VALUES (@CAT,@Category,@v_type)"
        cmd = New SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@CAT", TextBox1.Text)
            .Parameters.AddWithValue("@Category", TextBox2.Text)
            .Parameters.AddWithValue("@v_type", ComboBox1.Text)
        End With
        cmd.ExecuteNonQuery()
        cmd.Dispose()
        MsgBox("New Category has been added successfully!", vbInformation, "New Category")
        CreateNewAutoNumber()
        AutoNumber()
        readcategory()
        TextBox2.Clear()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        Dim i As Integer = DataGridView1.CurrentRow.Index

        If e.ColumnIndex = 2 Then
            TextBox1.Text = DataGridView1.Item(0, i).Value
            TextBox2.Text = DataGridView1.Item(1, i).Value
            addupdatebtn()

        End If
    End Sub

    Sub addupdatebtn()
        Panel1.Controls.Clear()

        Dim btnupdate As New Button()
        btnupdate.Text = "Update Category"
        btnupdate.Name = "btn_updtctgry"
        btnupdate.Size = New Size(151, 23)
        btnupdate.Location = New Point(184, 3)
        btnupdate.BackColor = Color.DarkGreen
        btnupdate.ForeColor = Color.White
        btnupdate.FlatStyle = FlatStyle.Flat

        Dim btncancel As New Button()
        btncancel.Text = "Cancel"
        btncancel.Name = "btn_cncl"
        btncancel.Size = New Size(151, 23)
        btncancel.Location = New Point(341, 3)
        btncancel.BackColor = Color.Red
        btncancel.ForeColor = Color.Black
        btncancel.FlatStyle = FlatStyle.Flat

        ' Link the Save button to its click event
        AddHandler btnupdate.Click, AddressOf updtctgry_Click
        AddHandler btncancel.Click, AddressOf cancelcategory_Click
        Panel1.Controls.Add(btnupdate)
        Panel1.Controls.Add(btncancel)
    End Sub

    Private Sub updtctgry_Click(sender As Object, e As EventArgs)
        Dim existingname As Boolean = False
        str = "SELECT * FROM Category_tbl"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            If dr("Category").ToString.Equals(TextBox2.Text) Then
                existingname = True
            End If
        End While
        dr.Close()
        cmd.Dispose()

        If TextBox2.Text = "" Then
            MsgBox("Please fill up the category name", vbExclamation, "Category Name")
        ElseIf existingname = True Then
            MsgBox("Category name already exists!", vbExclamation, "Duplicate Category Name")
        Else
            str = "UPDATE Category_tbl SET Category=@Category WHERE CAT=@CAT"
            cmd = New SqlCommand(str, sqlconn)
            With cmd
                .Parameters.AddWithValue("@CAT", TextBox1.Text)
                .Parameters.AddWithValue("@Category", TextBox2.Text)
                .Parameters.AddWithValue("@v_type", ComboBox1.Text)

            End With
            cmd.ExecuteNonQuery()
            cmd.Dispose()
            MsgBox("Category has been updated successfully!", vbInformation, "Update Category")
            readcategory()
            AutoNumber()
            TextBox2.Clear()
            Addbutton()

        End If
    End Sub

    Private Sub TextBox3_TextChanged(sender As Object, e As EventArgs) Handles TextBox3.TextChanged

    End Sub

    Private Sub TextBox3_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox3.KeyPress
        If e.KeyChar = Convert.ToChar(Keys.Enter) Then
            If TextBox3.Text = "" Then
                readcategory()
            Else
                DataGridView1.Rows.Clear()
                str = "SELECT * FROM Category_tbl WHERE Category LIKE '%" & TextBox3.Text.Trim & "%'"
                cmd = New SqlCommand(str, sqlconn)
                dr = cmd.ExecuteReader
                While dr.Read
                    DataGridView1.Rows.Add(dr("CAT"), dr("Category"), "Edit", "Delete")
                End While
                dr.Close()
                cmd.Dispose()
            End If
        End If
    End Sub
End Class