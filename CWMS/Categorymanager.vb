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

    Private Sub EnsureCategoryConnectionOpen()
        If sqlconn Is Nothing Then
            Connect()
        ElseIf sqlconn.State = ConnectionState.Closed Then
            sqlconn.Open()
        End If
    End Sub

    Private Sub Categorymanager_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        EnsureCategoryConnectionOpen()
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

    Private Sub ResetCategoryForm()
        TextBox2.Clear()
        ComboBox1.SelectedIndex = -1
        ComboBox1.Text = String.Empty
        AutoNumber()
        Addbutton()
        readcategory()
    End Sub

    Sub readcategory()
        EnsureCategoryConnectionOpen()
        DataGridView1.Rows.Clear()

        Dim sql As String = "SELECT CAT, v_type, Category FROM Category_tbl ORDER BY CAT ASC"
        Using cmdLocal As New SqlCommand(sql, sqlconn)
            Using drLocal As SqlDataReader = cmdLocal.ExecuteReader()
                While drLocal.Read()
                    DataGridView1.Rows.Add(
                        drLocal("CAT").ToString(),
                        drLocal("v_type").ToString(),
                        drLocal("Category").ToString(),
                        "Edit",
                        "Delete"
                    )
                End While
            End Using
        End Using
    End Sub

    Sub AutoNumber()
        EnsureCategoryConnectionOpen()

        Dim sql As String = "SELECT MAX(NewNumber) FROM Autonumber WHERE pfx = @pfx"
        Using cmdLocal As New SqlCommand(sql, sqlconn)
            cmdLocal.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "CAT"
            Dim result As Object = cmdLocal.ExecuteScalar()

            If result Is Nothing OrElse IsDBNull(result) OrElse String.IsNullOrWhiteSpace(result.ToString()) Then
                CreateNewAutoNumber()
                Using cmdNext As New SqlCommand(sql, sqlconn)
                    cmdNext.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "CAT"
                    Dim nextVal As Object = cmdNext.ExecuteScalar()
                    TextBox1.Text = If(nextVal Is Nothing OrElse IsDBNull(nextVal), String.Empty, nextVal.ToString())
                End Using
            Else
                TextBox1.Text = result.ToString()
            End If
        End Using
    End Sub

    Sub CreateNewAutoNumber()
        Try
            EnsureCategoryConnectionOpen()
            Using cmdLocal As New SqlCommand("SP_AutoNumber", sqlconn)
                cmdLocal.CommandType = CommandType.StoredProcedure
                cmdLocal.Parameters.Add("@pfx", SqlDbType.VarChar, 20).Value = "CAT"
                cmdLocal.ExecuteNonQuery()
            End Using
        Catch ex As Exception
            MsgBox(ex.Message, MsgBoxStyle.Critical, "AutoNumber Error")
        End Try
    End Sub

    Sub Addbutton()
        Panel1.Controls.Clear()

        Dim btnadd As New Button() With {
            .Text = "Add Category",
            .Name = "btn_addcategory",
            .Size = New Size(151, 23),
            .Location = New Point(184, 3),
            .BackColor = Color.RoyalBlue,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }

        Dim btncancel As New Button() With {
            .Text = "Cancel",
            .Name = "btn_cncl",
            .Size = New Size(151, 23),
            .Location = New Point(341, 3),
            .BackColor = Color.Red,
            .ForeColor = Color.Black,
            .FlatStyle = FlatStyle.Flat
        }

        AddHandler btnadd.Click, AddressOf savecategory_Click
        AddHandler btncancel.Click, AddressOf cancelcategory_Click
        Panel1.Controls.Add(btnadd)
        Panel1.Controls.Add(btncancel)
    End Sub

    Private Sub cancelcategory_Click(sender As Object, e As EventArgs)
        TextBox2.Clear()
        ComboBox1.SelectedIndex = -1
        ComboBox1.Text = String.Empty
        Addbutton()
        Me.DialogResult = DialogResult.Cancel
        Me.Close()
    End Sub

    Private Sub savecategory_Click(sender As Object, e As EventArgs)
        Dim catId As String = TextBox1.Text.Trim()
        Dim catName As String = TextBox2.Text.Trim()
        Dim vehicleType As String = ComboBox1.Text.Trim()

        If String.IsNullOrWhiteSpace(catId) Then
            MsgBox("Category ID is missing.", MsgBoxStyle.Exclamation, "Missing ID")
            Return
        End If

        If String.IsNullOrWhiteSpace(catName) Then
            MsgBox("Please enter a category name.", MsgBoxStyle.Exclamation, "Category Name Required")
            TextBox2.Focus()
            Return
        End If

        If String.IsNullOrWhiteSpace(vehicleType) Then
            MsgBox("Please select a vehicle type.", MsgBoxStyle.Exclamation, "Vehicle Type Required")
            ComboBox1.Focus()
            Return
        End If

        EnsureCategoryConnectionOpen()

        Dim existingCat As Boolean = False
        Dim existingName As Boolean = False

        Dim checkSql As String = "SELECT CAT, Category, v_type FROM Category_tbl"
        Using cmdCheck As New SqlCommand(checkSql, sqlconn)
            Using drCheck As SqlDataReader = cmdCheck.ExecuteReader()
                While drCheck.Read()
                    If String.Equals(drCheck("CAT").ToString().Trim(), catId, StringComparison.OrdinalIgnoreCase) Then
                        existingCat = True
                    End If
                    If String.Equals(drCheck("Category").ToString().Trim(), catName, StringComparison.OrdinalIgnoreCase) AndAlso
                       String.Equals(drCheck("v_type").ToString().Trim(), vehicleType, StringComparison.OrdinalIgnoreCase) Then
                        existingName = True
                    End If
                End While
            End Using
        End Using

        If existingCat Then
            MsgBox("Category ID already exists!", MsgBoxStyle.Exclamation, "Duplicate Category")
            Return
        End If

        If existingName Then
            MsgBox("This category already exists for the selected vehicle type!", MsgBoxStyle.Exclamation, "Duplicate Category Name")
            Return
        End If

        Dim insertSql As String = "INSERT INTO Category_tbl (CAT, Category, v_type) VALUES (@CAT, @Category, @v_type)"
        Using cmdInsert As New SqlCommand(insertSql, sqlconn)
            cmdInsert.Parameters.Add("@CAT", SqlDbType.VarChar, 50).Value = catId
            cmdInsert.Parameters.Add("@Category", SqlDbType.VarChar, 100).Value = catName
            cmdInsert.Parameters.Add("@v_type", SqlDbType.VarChar, 50).Value = vehicleType
            cmdInsert.ExecuteNonQuery()
        End Using

        CreateNewAutoNumber()
        ResetCategoryForm()
        MsgBox("New Category has been added successfully!", MsgBoxStyle.Information, "New Category")
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        If e.RowIndex < 0 OrElse e.ColumnIndex < 0 Then Return

        Dim row As DataGridViewRow = DataGridView1.Rows(e.RowIndex)
        Dim catId As String = If(row.Cells(0).Value, String.Empty).ToString().Trim()
        Dim vType As String = If(row.Cells(1).Value, String.Empty).ToString().Trim()
        Dim catName As String = If(row.Cells(2).Value, String.Empty).ToString().Trim()

        If e.ColumnIndex = 3 Then
            ' Edit button column
            TextBox1.Text = catId
            ComboBox1.Text = vType
            TextBox2.Text = catName
            TextBox2.Focus()
            addupdatebtn()
        ElseIf e.ColumnIndex = 4 Then
            ' Delete button column
            Dim confirm = MsgBox($"Are you sure you want to delete category '{catName}' ({catId})?", MsgBoxStyle.YesNo + MsgBoxStyle.Question, "Confirm Delete")
            If confirm = MsgBoxResult.Yes Then
                EnsureCategoryConnectionOpen()
                Using cmdDel As New SqlCommand("DELETE FROM Category_tbl WHERE CAT = @CAT", sqlconn)
                    cmdDel.Parameters.Add("@CAT", SqlDbType.VarChar, 50).Value = catId
                    cmdDel.ExecuteNonQuery()
                End Using

                ResetCategoryForm()
                MsgBox("Category deleted successfully.", MsgBoxStyle.Information, "Delete Category")
            End If
        End If
    End Sub

    Sub addupdatebtn()
        Panel1.Controls.Clear()

        Dim btnupdate As New Button() With {
            .Text = "Update Category",
            .Name = "btn_updtctgry",
            .Size = New Size(151, 23),
            .Location = New Point(184, 3),
            .BackColor = Color.DarkGreen,
            .ForeColor = Color.White,
            .FlatStyle = FlatStyle.Flat
        }

        Dim btncancel As New Button() With {
            .Text = "Cancel",
            .Name = "btn_cncl",
            .Size = New Size(151, 23),
            .Location = New Point(341, 3),
            .BackColor = Color.Red,
            .ForeColor = Color.Black,
            .FlatStyle = FlatStyle.Flat
        }

        AddHandler btnupdate.Click, AddressOf updtctgry_Click
        AddHandler btncancel.Click, AddressOf cancelcategory_Click
        Panel1.Controls.Add(btnupdate)
        Panel1.Controls.Add(btncancel)
    End Sub

    Private Sub updtctgry_Click(sender As Object, e As EventArgs)
        Dim catId As String = TextBox1.Text.Trim()
        Dim catName As String = TextBox2.Text.Trim()
        Dim vehicleType As String = ComboBox1.Text.Trim()

        If String.IsNullOrWhiteSpace(catId) Then
            MsgBox("No category selected to update.", MsgBoxStyle.Exclamation, "Missing Category")
            Return
        End If

        If String.IsNullOrWhiteSpace(catName) Then
            MsgBox("Please enter a category name.", MsgBoxStyle.Exclamation, "Category Name Required")
            TextBox2.Focus()
            Return
        End If

        If String.IsNullOrWhiteSpace(vehicleType) Then
            MsgBox("Please select a vehicle type.", MsgBoxStyle.Exclamation, "Vehicle Type Required")
            ComboBox1.Focus()
            Return
        End If

        EnsureCategoryConnectionOpen()

        Dim duplicateOther As Boolean = False
        Dim dupSql As String = "SELECT CAT, Category, v_type FROM Category_tbl WHERE CAT <> @CAT"
        Using cmdDup As New SqlCommand(dupSql, sqlconn)
            cmdDup.Parameters.Add("@CAT", SqlDbType.VarChar, 50).Value = catId
            Using drDup As SqlDataReader = cmdDup.ExecuteReader()
                While drDup.Read()
                    If String.Equals(drDup("Category").ToString().Trim(), catName, StringComparison.OrdinalIgnoreCase) AndAlso
                       String.Equals(drDup("v_type").ToString().Trim(), vehicleType, StringComparison.OrdinalIgnoreCase) Then
                        duplicateOther = True
                        Exit While
                    End If
                End While
            End Using
        End Using

        If duplicateOther Then
            MsgBox("Another category with this name and vehicle type already exists!", MsgBoxStyle.Exclamation, "Duplicate Category Name")
            Return
        End If

        Dim updateSql As String = "UPDATE Category_tbl SET Category = @Category, v_type = @v_type WHERE CAT = @CAT"
        Using cmdUpd As New SqlCommand(updateSql, sqlconn)
            cmdUpd.Parameters.Add("@CAT", SqlDbType.VarChar, 50).Value = catId
            cmdUpd.Parameters.Add("@Category", SqlDbType.VarChar, 100).Value = catName
            cmdUpd.Parameters.Add("@v_type", SqlDbType.VarChar, 50).Value = vehicleType
            cmdUpd.ExecuteNonQuery()
        End Using

        ResetCategoryForm()
        MsgBox("Category has been updated successfully!", MsgBoxStyle.Information, "Update Category")
    End Sub

    Private Sub TextBox3_TextChanged(sender As Object, e As EventArgs) Handles TextBox3.TextChanged
        If String.IsNullOrWhiteSpace(TextBox3.Text) Then
            readcategory()
        End If
    End Sub

    Private Sub TextBox3_KeyPress(sender As Object, e As KeyPressEventArgs) Handles TextBox3.KeyPress
        If e.KeyChar = Convert.ToChar(Keys.Enter) Then
            e.Handled = True
            Dim filterText As String = TextBox3.Text.Trim()

            If String.IsNullOrWhiteSpace(filterText) Then
                readcategory()
                Return
            End If

            EnsureCategoryConnectionOpen()
            DataGridView1.Rows.Clear()

            Dim searchSql As String = "SELECT CAT, v_type, Category FROM Category_tbl WHERE Category LIKE @Search OR CAT LIKE @Search ORDER BY CAT ASC"
            Using cmdSearch As New SqlCommand(searchSql, sqlconn)
                cmdSearch.Parameters.Add("@Search", SqlDbType.VarChar, 120).Value = "%" & filterText & "%"
                Using drSearch As SqlDataReader = cmdSearch.ExecuteReader()
                    While drSearch.Read()
                        DataGridView1.Rows.Add(
                            drSearch("CAT").ToString(),
                            drSearch("v_type").ToString(),
                            drSearch("Category").ToString(),
                            "Edit",
                            "Delete"
                        )
                    End While
                End Using
            End Using
        End If
    End Sub
End Class