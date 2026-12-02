Imports Microsoft.Reporting.WinForms


Public Class GenComReport

    'round label

    'round label

    Private Sub GenComReport_Load(sender As Object, e As EventArgs) Handles MyBase.Load

    End Sub

    Private Sub Button1_Click(sender As Object, e As EventArgs) Handles Button1.Click
        Me.Transaction_tblTableAdapter.Fill(Me.DataSet1.Transaction_tbl, CDate(DateTimePicker1.Value.ToString()).ToString("MM/dd/yyyy"), CDate(DateTimePicker2.Value.ToString()).ToString("MM/dd/yyyy"))

        Dim parameterdfrom As ReportParameter = New ReportParameter("dfrom", CDate(DateTimePicker1.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdfrom)
        Dim parameterdto As ReportParameter = New ReportParameter("dto", CDate(DateTimePicker2.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdto)
        Dim parameterfname As ReportParameter = New ReportParameter("fname", Fname.ToString)
        ReportViewer1.LocalReport.SetParameters(parameterfname)
        Me.ReportViewer1.RefreshReport()
    End Sub
End Class