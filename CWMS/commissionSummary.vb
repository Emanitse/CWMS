Imports Microsoft.Reporting.WinForms
Public Class commissionSummary
    Dim stats As String
    Private Sub commissionSummary_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        If CommissionSumRep.ComboBox1.SelectedIndex = 0 Then
            stats = "To Release"
        Else
            stats = "Released"
        End If


        Me.Staff_TblTableAdapter.Fill(Me.DataSet1.Staff_Tbl, CDate(CommissionSumRep.DateTimePicker1.Value.ToString()).ToString("MM/dd/yyyy"), CDate(CommissionSumRep.DateTimePicker2.Value.ToString()).ToString("MM/dd/yyyy"), CommissionSumRep.ComboBox1.Text)

        Dim parameterdfrom As ReportParameter = New ReportParameter("dfrom", CDate(CommissionSumRep.DateTimePicker1.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdfrom)
        Dim parameterdto As ReportParameter = New ReportParameter("dto", CDate(CommissionSumRep.DateTimePicker2.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdto)
        Dim parameterfname As ReportParameter = New ReportParameter("fname", Fname.ToString)
        ReportViewer1.LocalReport.SetParameters(parameterfname)
        Dim parameterstats As ReportParameter = New ReportParameter("stats", stats.ToString)
        ReportViewer1.LocalReport.SetParameters(parameterstats)
        Me.ReportViewer1.RefreshReport()

    End Sub

    Private Sub ReportViewer1_Load(sender As Object, e As EventArgs) Handles ReportViewer1.Load

    End Sub
End Class