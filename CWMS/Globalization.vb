Imports System.Data.Sql
Imports System.Data.SqlClient
Imports System.IO

' Note: Because this module is named "Globalization", use full namespace paths
' (e.g., System.Globalization.CultureInfo, System.Globalization.NumberStyles) in other files.
Module Globalization
    Public sqlconn As New SqlConnection
    Public cmd As New SqlCommand
    Public dr As SqlDataReader
    Public query, str As String
    Public MenuID, UserID, Fname, Userlevel As String
    Public img() As Byte
    Public state As String

    Private Const DefaultConnectionString As String =
        "Server=LocalHost\SQLEXPRESS;Database=db_CWMS;Trusted_Connection=True;MultipleActiveResultSets=True;Connection Timeout=30;"

    Sub Connect()
        Try
            If sqlconn Is Nothing Then
                sqlconn = New SqlConnection()
            End If

            If sqlconn.State = ConnectionState.Open Then
                sqlconn.Close()
            End If

            sqlconn.ConnectionString = DefaultConnectionString
            sqlconn.Open()
        Catch ex As Exception
            MsgBox("Error in Connection please contact Administrator" & vbCrLf & ex.Message,
                   MsgBoxStyle.Critical,
                   "Connection error")
        End Try
    End Sub
End Module