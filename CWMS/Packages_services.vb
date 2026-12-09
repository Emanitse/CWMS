Imports System.Data.SqlClient
Imports System.Linq

Public Class Packages_services
    Dim catid As String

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

    Private Sub Packages_services_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        readservice()
        loadcategories()
        CenterWithinPanel1()
    End Sub

    Private Sub Packages_services_Shown(sender As Object, e As EventArgs) Handles Me.Shown
        CenterWithinPanel1()
    End Sub

    Private Sub Packages_services_Resize(sender As Object, e As EventArgs) Handles Me.Resize
        CenterWithinPanel1()
    End Sub

    Sub loadcategories()
        ComboBox1.Items.Clear()

        With ComboBox1
            .Items.Add("All")
            str = "Select * from Category_tbl where v_type = '" & Packages_Add.ComboBox2.Text & "'"
            cmd = New SqlClient.SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            While dr.Read

                .Items.Add(dr("Category"))
            End While
            dr.Close()
            cmd.Dispose()
        End With
    End Sub

    Sub readservice()
        DataGridView1.Rows.Clear()

        If ComboBox1.Text = "" Or ComboBox1.SelectedIndex = 0 Then
            str = "Select * from Service_tbl where v_type = '" & Packages_Add.ComboBox2.Text & "'"
        Else
            str = "Select * from Service_tbl where v_type = '" & Packages_Add.ComboBox2.Text & "' and CAT = '" & catid.ToString & "'"
        End If
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("v_type"), "Include")

        End While
        dr.Close()
        cmd.Dispose()
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Me.Close()
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged
        If ComboBox1.SelectedIndex = 0 Then
            readservice()
        Else
            str = "Select * from Category_tbl where Category = '" & ComboBox1.Text & "'"
            cmd = New SqlClient.SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            While dr.Read
                catid = dr("CAT")
            End While
            dr.Close()
            cmd.Dispose()
            readservice()
        End If
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        Dim i As Integer = DataGridView1.CurrentRow.Index
        Dim exist As Boolean = False
        If e.ColumnIndex = 3 Then
            With Packages_Add
                If .DataGridView1.Rows.Count = 0 Then
                    .DataGridView1.Rows.Add(DataGridView1.Item(0, i).Value, DataGridView1.Item(1, i).Value, DataGridView1.Item(2, i).Value, "Remove")
                    .Label7.Text = .DataGridView1.Rows.Count
                Else
                    For Each x As DataGridViewRow In .DataGridView1.Rows
                        If x.Cells(0).Value = DataGridView1.Item(0, i).Value Then
                            exist = True
                        End If
                    Next
                    If exist = False Then
                        .DataGridView1.Rows.Add(DataGridView1.Item(0, i).Value, DataGridView1.Item(1, i).Value, DataGridView1.Item(2, i).Value, "Remove")
                        .Label7.Text = .DataGridView1.Rows.Count

                    Else
                        MsgBox("Service already added!", vbExclamation, "Duplicate Service")
                    End If
                End If
            End With
        End If
    End Sub
End Class