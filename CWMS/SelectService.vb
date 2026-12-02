Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.Diagnostics.Eventing.Reader
Imports System.IO

Public Class SelectService
    Private Sub SelectService_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Connect()
        readservice()
    End Sub

    Sub readservice()
        Dim i As Integer = Transaction.DataGridView1.CurrentRow.Index

        DataGridView1.Rows.Clear()
        str = "Select * from Service_tbl as S inner join Category_tbl as C on C.CAT = S.CAT where S.v_type = '" & Transaction.DataGridView1.Item(2, i).Value & "'"
        cmd = New SqlCommand(str, sqlconn)
        dr = cmd.ExecuteReader

        While dr.Read
            If Transaction.DataGridView1.Item(2, i).Value.Equals("2 Wheels") And Transaction.DataGridView1.Item(3, i).Value.Equals("Small") Then
                DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("Category"), dr("v_type"), dr("v_small"), "Add")
            ElseIf Transaction.DataGridView1.Item(2, i).Value.Equals("2 Wheels") And Transaction.DataGridView1.Item(3, i).Value.Equals("Large") Then
                DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("Category"), dr("v_type"), dr("v_large"), "Add")
            ElseIf Transaction.DataGridView1.Item(2, i).Value.Equals("4 Wheels") And Transaction.DataGridView1.Item(3, i).Value.Equals("Small") Then
                DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("Category"), dr("v_type"), dr("v_small"), "Add")
            ElseIf Transaction.DataGridView1.Item(2, i).Value.Equals("4 Wheels") And Transaction.DataGridView1.Item(3, i).Value.Equals("Medium") Then
                DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("Category"), dr("v_type"), dr("v_medium"), "Add")
            ElseIf Transaction.DataGridView1.Item(2, i).Value.Equals("4 Wheels") And Transaction.DataGridView1.Item(3, i).Value.Equals("Large") Then
                DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("Category"), dr("v_type"), dr("v_large"), "Add")
            ElseIf Transaction.DataGridView1.Item(2, i).Value.Equals("4 Wheels") And Transaction.DataGridView1.Item(3, i).Value.Equals("Extra Large") Then
                DataGridView1.Rows.Add(dr("SVC"), dr("Servicename"), dr("Category"), dr("v_type"), dr("v_extra"), "Add")
            End If
        End While
        dr.Close()
        cmd.Dispose()

    End Sub

    Private Sub DataGridView1_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellContentClick
        If e.ColumnIndex = 5 Then

            Dim i As Integer = DataGridView1.CurrentRow.Index
            Dim existing As Boolean = False
            With Transaction
                If .DataGridView2.Rows.Count = 0 Then
                    .DataGridView2.Rows.Add(DataGridView1.Item(0, i).Value, DataGridView1.Item(1, i).Value, DataGridView1.Item(4, i).Value, "Remove")
                    Transaction.updatetotals()
                Else
                    For Each x As DataGridViewRow In .DataGridView2.Rows
                        If x.Cells(0).Value = DataGridView1.Item(0, i).Value Then
                            existing = True
                            Exit For
                        End If

                    Next


                    If existing = True Then
                        MsgBox("Service already exists", MsgBoxStyle.Critical, "duplicate service")
                    Else
                        .DataGridView2.Rows.Add(DataGridView1.Item(0, i).Value, DataGridView1.Item(1, i).Value, DataGridView1.Item(4, i).Value, "Remove")
                        Transaction.updatetotals()
                    End If
                End If

            End With



        End If
    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Me.Close()
    End Sub
End Class