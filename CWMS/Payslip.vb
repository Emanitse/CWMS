
Imports Microsoft.Reporting.WinForms
Public Class Payslip
    Private Sub Payslip_Load(sender As Object, e As EventArgs) Handles MyBase.Load

        Me.Commission_tblTableAdapter.Fill(Me.DataSet1.Commission_tbl, CommissionStaff.TextBox1.Text, CDate(CommissionStaff.DateTimePicker1.Value.ToString()).ToString("MM/dd/yyyy"), CDate(CommissionStaff.DateTimePicker2.Value.ToString()).ToString("MM/dd/yyyy"))

        Dim parameterdfrom As ReportParameter = New ReportParameter("dfrom", CDate(CommissionSumRep.DateTimePicker1.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdfrom)
        Dim parameterdto As ReportParameter = New ReportParameter("dto", CDate(CommissionSumRep.DateTimePicker2.Value))
        ReportViewer1.LocalReport.SetParameters(parameterdto)
        Dim parameterfname As ReportParameter = New ReportParameter("fname", Fname.ToString)
        ReportViewer1.LocalReport.SetParameters(parameterfname)
        Dim parameterdcount As ReportParameter = New ReportParameter("dcount", CommissionStaff.Label8.Text)
        ReportViewer1.LocalReport.SetParameters(parameterdcount)
        Dim parameterscount As ReportParameter = New ReportParameter("scount", CommissionStaff.Label9.Text)
        ReportViewer1.LocalReport.SetParameters(parameterscount)
        Dim parametersttlearnings As ReportParameter = New ReportParameter("ttlearnings", CommissionStaff.Label10.Text)
        ReportViewer1.LocalReport.SetParameters(parametersttlearnings)
        Dim parametersttlempname As ReportParameter = New ReportParameter("empname", CommissionStaff.TextBox2.Text)
        ReportViewer1.LocalReport.SetParameters(parametersttlempname)
        Dim parametersref As ReportParameter = New ReportParameter("ref", CommissionStaff.TextBox3.Text)
        ReportViewer1.LocalReport.SetParameters(parametersref)
        Me.ReportViewer1.RefreshReport()

    End Sub
End Class