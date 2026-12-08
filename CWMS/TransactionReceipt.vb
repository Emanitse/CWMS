Imports System.Data.SqlClient
Imports Microsoft.Reporting.WinForms

Public Class TransactionReceipt
    Private targetTransactionNo As String = ""

    Public Sub ShowReceiptForTransaction(ByVal trNumber As String, Optional ByVal ownerForm As IWin32Window = Nothing)
        targetTransactionNo = If(trNumber, "").Trim()
        If ownerForm IsNot Nothing Then
            Me.ShowDialog(ownerForm)
        Else
            Me.ShowDialog()
        End If
    End Sub

    Private Sub EnsureReportConnection()
        If sqlconn Is Nothing OrElse String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Connect()
        End If

        If Me.DataTable1TableAdapter IsNot Nothing AndAlso sqlconn IsNot Nothing AndAlso
           Not String.IsNullOrWhiteSpace(sqlconn.ConnectionString) Then
            Me.DataTable1TableAdapter.Connection = New SqlConnection(sqlconn.ConnectionString)
        End If
    End Sub

    Private Sub LoadReceiptData(ByVal trNumber As String)
        EnsureReportConnection()
        Me.DataTable1TableAdapter.Fill(Me.DataSet1.DataTable1, trNumber)
        Me.ReportViewer1.RefreshReport()
    End Sub

    Private Sub TransactionReceipt_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Try
            Dim trToLoad As String = If(Not String.IsNullOrWhiteSpace(targetTransactionNo),
                                        targetTransactionNo,
                                        Transaction.TextBox1.Text.Trim())
            LoadReceiptData(trToLoad)
        Catch ex As Exception
            MessageBox.Show("Unable to load receipt report: " & ex.Message,
                            "Report Connection Error",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error)
        Finally
            targetTransactionNo = ""
        End Try
    End Sub
End Class