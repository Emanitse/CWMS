Imports Microsoft.Reporting.WinForms


Public Class TransactionReceipt
    Private Sub TransactionReceipt_Load(sender As Object, e As EventArgs) Handles MyBase.Load


        Me.DataTable1TableAdapter.Fill(Me.DataSet1.DataTable1, Transaction.TextBox1.Text)
        Me.ReportViewer1.RefreshReport()
    End Sub

    Private Sub ReportViewer1_Load(sender As Object, e As EventArgs) Handles ReportViewer1.Load

    End Sub
End Class