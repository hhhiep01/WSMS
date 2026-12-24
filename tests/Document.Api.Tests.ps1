param(
    [string]$BaseUrl = 'http://localhost:5141',
    [string]$AdminEmail = $env:DOCUMENT_TEST_ADMIN_EMAIL,
    [string]$AdminPassword = $env:DOCUMENT_TEST_ADMIN_PASSWORD,
    [int]$UploadLimitMb = 20,
    [string]$StorageRoot = ''
)
# Run only against a development database. Creates and removes its own fixtures.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Net.Http
$client = [System.Net.Http.HttpClient]::new()
$ids = [System.Collections.Generic.List[string]]::new()
$script:checks = 0
$userId = $null
$admin = $null
function Assert($condition, [string]$message) {
    if (!$condition) { throw $message }
    $script:checks++
}
function Send([string]$method, [string]$path, [string]$token = '', $body = $null, $content = $null, [int]$expected = 200) {
    $request = [System.Net.Http.HttpRequestMessage]::new([System.Net.Http.HttpMethod]::new($method), "$BaseUrl$path")
    if ($token) { $request.Headers.Authorization = [System.Net.Http.Headers.AuthenticationHeaderValue]::new('Bearer', $token) }
    if ($null -ne $content) { $request.Content = $content }
    elseif ($null -ne $body) { $request.Content = [System.Net.Http.StringContent]::new(($body | ConvertTo-Json -Depth 10), [Text.Encoding]::UTF8, 'application/json') }
    try {
        $response = $client.SendAsync($request).GetAwaiter().GetResult()
        $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
        Assert ([int]$response.StatusCode -eq $expected) "$method $path expected $expected, got $([int]$response.StatusCode): $text"
        if ($response.Content.Headers.ContentType.MediaType -eq 'application/json') { return ($text | ConvertFrom-Json) }
        return $text
    }
    finally {
        if ($response) { $response.Dispose() }
        $request.Dispose()
    }
}
function Upload([string]$id, [string]$token, [string]$name, [string]$text, [int]$expected = 200) {
    $multipart = [System.Net.Http.MultipartFormDataContent]::new()
    $bytes = [System.Net.Http.ByteArrayContent]::new([Text.Encoding]::UTF8.GetBytes($text))
    $multipart.Add($bytes, 'file', $name)
    return (Send POST "/api/documents/$id/file" $token -content $multipart -expected $expected)
}
try {
    if (!$AdminEmail -or !$AdminPassword) { throw 'Set DOCUMENT_TEST_ADMIN_EMAIL and DOCUMENT_TEST_ADMIN_PASSWORD.' }
    $admin = (Send POST '/api/Auth/login' -body @{userEmail=$AdminEmail;password=$AdminPassword}).result.token
    Assert (![string]::IsNullOrEmpty($admin)) 'Admin token missing'
    $tag = 'document-test-' + [Guid]::NewGuid().ToString('N')
    $password = [Guid]::NewGuid().ToString('N') + '!Aa1'
    $email = "$tag@example.test"
    $userId = (Send POST '/api/Auth/register' -body @{email=$email;password=$password;confirmPassword=$password;fullName='Document test USER'}).result.id
    $user = (Send POST '/api/Auth/login' -body @{userEmail=$email;password=$password}).result.token
    $swagger = Send GET '/swagger/v1/swagger.json'
    Assert ($null -ne $swagger.paths.'/api/documents/{id}/file'.post.requestBody.content.'multipart/form-data') 'Swagger upload missing'
    Assert ($swagger.components.schemas.CreateDocumentRequest.properties.documentDate.format -eq 'date') 'Swagger date mapping'
    $null = Send GET '/api/documents' -expected 401
    $null = Send POST '/api/documents' $admin @{documentName='   '} -expected 400
    $null = Send POST '/api/documents' $admin @{documentName=('x' * 256)} -expected 400
    $null = Send POST '/api/documents' $admin @{documentName='valid';documentNumber=('x' * 101)} -expected 400
    $null = Send POST '/api/documents' $admin @{documentName='valid';documentDate='2026-02-30'} -expected 400
    $body = @{documentName="  $tag title  ";documentNumber="  $tag  ";documentDate='2026-09-01';note='  note  ';createdBy=$userId;createdDate='2000-01-01';filePath='D:\unsafe.pdf'}
    $id = (Send POST '/api/documents' $admin $body).result.id
    $ids.Add($id)
    $doc = (Send GET "/api/documents/$id" $admin).result
    Assert ($doc.documentName -eq "$tag title" -and $doc.documentNumber -eq $tag -and $doc.note -eq 'note') 'Metadata trimming'
    Assert ($doc.documentDate -eq '2026-09-01') 'Date shifted'
    Assert ($doc.createdBy -ne $userId -and $doc.createdBy -and $doc.createdDate -and $doc.createdDate -notlike '2000*') 'Creator/audit spoof accepted'
    Assert ($null -eq $doc.filePath -and $null -eq $doc.createdByAccount) 'Unsafe path or navigation exposed'
    $secondId = (Send POST '/api/documents' $admin @{documentName="$tag duplicate";documentNumber=$tag}).result.id
    $ids.Add($secondId)
    $optional = (Send GET "/api/documents/$secondId" $user).result
    Assert ($null -eq $optional.documentDate -and $null -eq $optional.filePath -and $null -eq $optional.note) 'Optional fields must remain null'
    $null = Send GET '/api/documents' $admin
    $list = (Send GET "/api/documents?search=$tag&pageSize=1" $user).result
    Assert ($list.totalCount -eq 2 -and @($list.items).Count -eq 1) 'Search/pagination failed'
    $list = (Send GET "/api/documents?search=$tag&dateFrom=2026-09-01&dateTo=2026-09-01" $user).result
    Assert ($list.totalCount -eq 1) 'Inclusive date filter failed'
    $null = Send GET '/api/documents?pageSize=0' $admin -expected 400
    $null = Send GET '/api/documents?dateFrom=2026-09-02&dateTo=2026-09-01' $admin -expected 400
    $null = Send GET "/api/documents/$id" $user
    $missing = [Guid]::NewGuid()
    $null = Send GET "/api/documents/$missing" $admin -expected 404
    $null = Send PUT "/api/documents/$missing" $admin @{documentName='valid'} -expected 404
    $null = Send DELETE "/api/documents/$missing" $admin -expected 404
    $null = Send POST '/api/documents' $user @{documentName='forbidden'} -expected 403
    $null = Send PUT "/api/documents/$id" $user @{documentName='forbidden'} -expected 403
    $null = Send DELETE "/api/documents/$id" $user -expected 403
    $null = Send GET "/api/documents/$id/file" $user -expected 404
    $null = Upload $id $user 'test.pdf' 'forbidden' 403
    $null = Upload $id $admin 'test.exe' 'invalid' 400
    $null = Upload $id $admin 'test.pdf' '' 400
    $null = Upload $id $admin 'oversized.pdf' ('x' * (($UploadLimitMb * 1024 * 1024) + 1)) 400
    $null = Upload $missing $admin 'test.pdf' 'missing' 404
    $firstKey = (Upload $id $admin 'test.pdf' '%PDF-1.4 first').result.filePath
    Assert ($firstKey -match '^documents/[a-f0-9-]+\.pdf$') 'Invalid storage reference'
    $null = Send GET "/api/documents/$id/file" -expected 401
    Assert ((Send GET "/api/documents/$id/file" $user) -eq '%PDF-1.4 first') 'Downloaded bytes differ'
    $null = Send PUT "/api/documents/$id" $admin @{documentName="$tag updated";documentDate='2026-09-02';createdBy=$userId;filePath='../../unsafe'}
    $updated = (Send GET "/api/documents/$id" $admin).result
    Assert ($updated.filePath -eq $firstKey -and $updated.createdBy -eq $doc.createdBy -and $updated.createdDate -eq $doc.createdDate) 'Update overwrote immutable fields'
    Assert ($updated.documentDate -eq '2026-09-02' -and $updated.modifiedDate) 'Update/audit failed'
    $secondKey = (Upload $id $admin 'replacement.PDF' '%PDF-1.4 second').result.filePath
    Assert ($firstKey -ne $secondKey) 'Replacement key not changed'
    if ($StorageRoot) {
        Assert (!(Test-Path -LiteralPath (Join-Path $StorageRoot $firstKey))) 'Old file was not cleaned up'
        Assert (Test-Path -LiteralPath (Join-Path $StorageRoot $secondKey)) 'Replacement file not on disk'
    }
    Assert ((Send GET "/api/documents/$id/file" $user) -eq '%PDF-1.4 second') 'Replacement content wrong'
    $null = Send DELETE "/api/documents/$id" $admin
    $ids.Remove($id) | Out-Null
    if ($StorageRoot) { Assert (!(Test-Path -LiteralPath (Join-Path $StorageRoot $secondKey))) 'Deleted Document file was not cleaned up' }
    $null = Send GET "/api/documents/$id" $user -expected 404
    $null = Send GET "/api/documents/$id/file" $user -expected 404
    Write-Output "PASS: $script:checks checks; CRUD, validation, search, date, audit, roles, upload/replace/download, Swagger."
}
finally {
    foreach ($fixtureId in $ids) { $null = Send DELETE "/api/documents/$fixtureId" $admin }
    if ($userId -and $admin) { $null = Send DELETE "/api/UserAccount/$userId" $admin }
    $client.Dispose()
}
