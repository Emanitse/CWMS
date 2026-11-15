Public Class Packages_services
    Dim catid As String
    Private Sub Packages_services_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        readservice()
        loadcategories()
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