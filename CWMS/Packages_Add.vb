Imports System.Data.Sql
Imports System.Data.SqlClient

Public Class Packages_Add
    Private Sub Packages_Add_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        readservices()
    End Sub
    Sub readservices()

        DataGridView1.Rows.Clear()
        If ComboBox2.Text = Nothing And ComboBox1.Text = Nothing Then
            str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT"
        ElseIf ComboBox2.Text IsNot Nothing And (ComboBox1.Text = Nothing Or ComboBox1.Text = "All") Then
            str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT where S.v_type = '" & ComboBox2.Text & "'"
        ElseIf ComboBox2.Text IsNot Nothing And ComboBox1.Text IsNot Nothing Then
            str = "Select * from Service_tbl as S inner join Category_tbl as C on S.CAT = C.CAT where S.v_type = '" & ComboBox2.Text & "' and C.Category = '" & ComboBox1.Text & "'"

        End If
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader
        While dr.Read
            DataGridView1.Rows.Add(False, dr("SVC"), dr("Category"), dr("Servicename"))

        End While
        dr.Close()
        cmd.Dispose()

        DataGridView1.Columns(0).ReadOnly = False
    End Sub

    Sub AutoNumber()
        Dim number As String
        str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
        cmd = New SqlClient.SqlCommand(str, sqlconn)
        With cmd
            .Parameters.AddWithValue("@pfx", "PCK")
            If IsDBNull(cmd.ExecuteScalar) Then
                CreateNewAutoNumber()
                Dim number1 As String
                str = "SELECT Max(NewNumber) FROM Autonumber where pfx = @pfx"
                cmd = New SqlClient.SqlCommand(str, sqlconn)
                With cmd
                    .Parameters.AddWithValue("@pfx  ", "PCK")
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
                .Parameters.AddWithValue("@pfx", "PCK")
            End With
            cmd.ExecuteScalar()
            cmd.Dispose()
        Catch ex As Exception
            MsgBox(ex.Message)
        End Try
    End Sub

    Sub loadcategory()
        With ComboBox1
            .Items.Clear()
            .Items.Add("All")
            str = "SELECT * FROM Category_tbl where v_type = '" & ComboBox2.Text & "' order by CAT ASC"
            cmd = New SqlCommand(str, sqlconn)
            dr = cmd.ExecuteReader
            While dr.Read
                .Items.Add(dr("Category"))
            End While
            dr.Close()
            cmd.Dispose()

        End With
    End Sub

    Private Sub ComboBox2_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox2.SelectedIndexChanged
        loadcategory()
        readservices()
    End Sub

    Private Sub ComboBox1_SelectedIndexChanged(sender As Object, e As EventArgs) Handles ComboBox1.SelectedIndexChanged

        readservices()
    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick

    End Sub

    Private Sub DataGridView1_CurrentCellDirtyStateChanged(sender As Object, e As EventArgs) Handles DataGridView1.CurrentCellDirtyStateChanged
        If TypeOf DataGridView1.CurrentCell Is DataGridViewCheckBoxCell Then
            DataGridView1.CommitEdit(DataGridViewDataErrorContexts.Commit)
        End If
    End Sub

    Private Sub DataGridView1_DataMemberChanged(sender As Object, e As EventArgs) Handles DataGridView1.DataMemberChanged

    End Sub

    Private Sub DataGridView1_CellValueChanged(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellValueChanged
        Dim checkedCount As Integer = DataGridView1.Rows.Cast(Of DataGridViewRow)().
      Count(Function(row) Not row.IsNewRow AndAlso Convert.ToBoolean(row.Cells(0).Value) = True)


        Label7.Text = checkedCount
    End Sub
End Class