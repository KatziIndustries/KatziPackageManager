set -e


if [[ $1 == "" ]] then
    echo No version specified;
    exit;
fi

VERSION=$1

echo "Creating release for version $VERSION"


cd ..

# docker build --target export --output type=local,dest=./dist/linux-x64 .

KPM_BINARY=$(realpath ./dist/linux-x64/kpm)

cd dist/linux-x64
tar -cvzf kpm-linux-x86_64.tar.gz kpm

KPM_TAR=$(realpath kpm-linux-x86_64.tar.gz)

cd ../../Cli

rm -rf vendor/Release
mkdir -p vendor/Release

# Create Tar Package

mkdir -p vendor/Tar/$VERSION
cp $KPM_TAR vendor/Tar/$VERSION

cp $KPM_TAR vendor/Release

# Create Katzi Package

cat << EOF > vendor/KatziPackage/metadata
Name: KatziPackageManager
Description: A manager for all your Katzi Packages
Version: $VERSION
Architecture: x86_64
Type: Application
Url: https://github.com/KatziIndustries/KatziPackageManager
EOF

cp $KPM_BINARY vendor/KatziPackage/files/usr/bin
kpm build vendor/KatziPackage

mv vendor/KatziPackage.kpg vendor/Release/KatziPackageManager.kpg

# Create Arch PKGBUILD

cat << EOF > vendor/Arch/PKGBUILD
pkgname=kpm
pkgver=$VERSION
pkgrel=1
pkgdesc="A manager for katzi packages"
arch=('x86_64')
url="https://github.com/KatziIndustries/KatziPackageManager"
license=('GPLv3')
depends=('sqlite')
makedepends=('curl' 'tar')
source=("https://github.com/KatziIndustries/KatziPackageManager/releases/download/kpm-\${pkgver}/kpm-linux-x86_64.tar.gz")
sha256sums=('SKIP')

build() {
    tar -xf kpm-linux-x86_64.tar.gz
}

package() {
    install -Dm755 "\$srcdir/kpm" \\
        "\$pkgdir/usr/bin/kpm"
}
EOF

cp vendor/Arch/PKGBUILD vendor/Release

# Create Debian Package

mkdir -p vendor/Debian/kpm_"$VERSION"_amd64
cp -a vendor/Debian/kpm_1.0.0_amd64/* vendor/Debian/kpm_"$VERSION"_amd64/.

cat << EOF > vendor/Debian/kpm_"$VERSION"_amd64/DEBIAN/control
Package: kpm
Version: $VERSION
Section: utils
Priority: optional
Architecture: amd64
Depends: libc6 (>= 2.31), libsqlite3-0
Maintainer: AaronoLW <aaron@katzi.org>
Description: A manager for all your Katzi Packages
EOF

cp $KPM_BINARY vendor/Debian/kpm_"$VERSION"_amd64/usr/local/bin

dpkg-deb --build --root-owner-group vendor/Debian/kpm_"$VERSION"_amd64
mv vendor/Debian/kpm_"$VERSION"_amd64.deb vendor/Release

# Create Fedora Package

# help

rm $KPM_TAR
